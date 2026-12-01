using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using HmKorozyon.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace HmKorozyon.Helpers
{
    public class SpamDatabaseService
    {
        private readonly string _connectionString;
        private readonly string _sqliteBackupPath;
        private readonly string _messagesJsonPath;
        private readonly ILogger<SpamDatabaseService> _logger;
        private readonly object _lock = new();
        private bool _schemaInitialized = false;
        private bool _migrationCompleted = false;

        public string? LastConnectionError { get; private set; }

        public SpamDatabaseService(IWebHostEnvironment env, IConfiguration config, ILogger<SpamDatabaseService> logger)
        {
            _logger = logger;
            _connectionString = config.GetConnectionString("SpamDatabase") ?? string.Empty;

            _sqliteBackupPath = Path.Combine(env.ContentRootPath, "Data", "spam.db");
            var webRoot = env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");
            _messagesJsonPath = Path.Combine(webRoot, "data", "messages.json");

            TryInitialize();
        }

        public bool TryInitialize()
        {
            lock (_lock)
            {
                if (string.IsNullOrWhiteSpace(_connectionString))
                {
                    LastConnectionError = "ConnectionStrings:SpamDatabase ayarlanmamış.";
                    return false;
                }

                try
                {
                    if (!_schemaInitialized)
                    {
                        EnsureDatabaseExists();
                        EnsureTableExists();
                        _schemaInitialized = true;
                    }

                    if (!_migrationCompleted)
                    {
                        MigrateLegacySpamData();
                        _migrationCompleted = true;
                    }

                    LastConnectionError = null;
                    return true;
                }
                catch (Exception ex)
                {
                    LastConnectionError = ex.Message;
                    _logger.LogWarning(ex, "PostgreSQL Spam veritabanına bağlanılamadı: {Message}", ex.Message);
                    return false;
                }
            }
        }

        private void EnsureDatabaseExists()
        {
            var builder = new NpgsqlConnectionStringBuilder(_connectionString);
            var targetDb = builder.Database;
            if (string.IsNullOrWhiteSpace(targetDb))
            {
                targetDb = "hmkorozyon_spam";
                builder.Database = targetDb;
            }

            // Hedef veritabanına bağlanmayı dene; yoksa 'postgres' üzerinden oluştur
            try
            {
                using var testConn = new NpgsqlConnection(_connectionString);
                testConn.Open();
                return;
            }
            catch (PostgresException pgEx) when (pgEx.SqlState == "3D000") // invalid_catalog_name (database does not exist)
            {
                var adminBuilder = new NpgsqlConnectionStringBuilder(_connectionString)
                {
                    Database = "postgres"
                };

                using var adminConn = new NpgsqlConnection(adminBuilder.ConnectionString);
                adminConn.Open();

                var safeDbName = targetDb.Replace("\"", "\"\"");
                using var checkCmd = adminConn.CreateCommand();
                checkCmd.CommandText = "SELECT 1 FROM pg_database WHERE datname = @dbName;";
                checkCmd.Parameters.AddWithValue("dbName", targetDb);

                if (checkCmd.ExecuteScalar() == null)
                {
                    using var createCmd = adminConn.CreateCommand();
                    createCmd.CommandText = $"CREATE DATABASE \"{safeDbName}\";";
                    createCmd.ExecuteNonQuery();
                }
            }
        }

        private void EnsureTableExists()
        {
            using var connection = new NpgsqlConnection(_connectionString);
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = @"
                CREATE TABLE IF NOT EXISTS spam_messages (
                    id TEXT PRIMARY KEY,
                    date TEXT NOT NULL,
                    name TEXT NOT NULL,
                    email TEXT NOT NULL,
                    phone TEXT NOT NULL,
                    subject TEXT NOT NULL,
                    message TEXT NOT NULL,
                    is_read BOOLEAN NOT NULL DEFAULT FALSE,
                    spam_reason TEXT NULL,
                    created_at_utc TIMESTAMPTZ NOT NULL DEFAULT NOW()
                );
                CREATE INDEX IF NOT EXISTS ix_spam_messages_created_at_utc ON spam_messages (created_at_utc DESC);
            ";
            command.ExecuteNonQuery();
        }

        private void MigrateLegacySpamData()
        {
            var toMigrate = new List<(MessageItem Msg, DateTime CreatedAtUtc)>();

            // 1. Varsa SQLite (Data/spam.db) içindeki spam mesajlarını oku
            if (File.Exists(_sqliteBackupPath))
            {
                try
                {
                    using var sqliteConn = new SqliteConnection($"Data Source={_sqliteBackupPath}");
                    sqliteConn.Open();
                    using var cmd = sqliteConn.CreateCommand();
                    cmd.CommandText = "SELECT Id, Date, Name, Email, Phone, Subject, Message, IsRead, SpamReason, CreatedAtUtc FROM SpamMessages;";
                    using var reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        var createdStr = reader.IsDBNull(9) ? null : reader.GetString(9);
                        var createdAt = DateTime.TryParse(createdStr, out var dt) ? dt.ToUniversalTime() : DateTime.UtcNow;
                        toMigrate.Add((new MessageItem
                        {
                            Id = reader.GetString(0),
                            Date = reader.GetString(1),
                            Name = reader.GetString(2),
                            Email = reader.GetString(3),
                            Phone = reader.GetString(4),
                            Subject = reader.GetString(5),
                            Message = reader.GetString(6),
                            IsRead = reader.GetInt32(7) == 1,
                            IsSpam = true,
                            SpamReason = reader.IsDBNull(8) ? null : reader.GetString(8)
                        }, createdAt));
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "SQLite spam.db verileri okunurken hata oluştu.");
                }
            }

            // 2. Varsa messages.json içindeki IsSpam=true mesajları da al ve JSON'dan temizle
            List<MessageItem>? cleanedNormalMessages = null;
            if (File.Exists(_messagesJsonPath))
            {
                try
                {
                    var json = File.ReadAllText(_messagesJsonPath);
                    var allMessages = JsonSerializer.Deserialize<List<MessageItem>>(json);
                    if (allMessages != null && allMessages.Any(m => m.IsSpam))
                    {
                        var spamList = allMessages.Where(m => m.IsSpam).ToList();
                        cleanedNormalMessages = allMessages.Where(m => !m.IsSpam).ToList();

                        var baseTime = DateTime.UtcNow;
                        for (int i = 0; i < spamList.Count; i++)
                        {
                            toMigrate.Add((spamList[i], baseTime.AddMilliseconds(-i)));
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "messages.json spam taraması sırasında hata oluştu.");
                }
            }

            if (toMigrate.Any())
            {
                using var pgConn = new NpgsqlConnection(_connectionString);
                pgConn.Open();
                using var tx = pgConn.BeginTransaction();

                foreach (var item in toMigrate)
                {
                    InsertSpamInternal(pgConn, tx, item.Msg, item.CreatedAtUtc);
                }

                tx.Commit();
            }

            if (cleanedNormalMessages != null)
            {
                var options = new JsonSerializerOptions { WriteIndented = true };
                File.WriteAllText(_messagesJsonPath, JsonSerializer.Serialize(cleanedNormalMessages, options));
            }
        }

        private static void InsertSpamInternal(NpgsqlConnection connection, NpgsqlTransaction? transaction, MessageItem msg, DateTime createdAtUtc)
        {
            using var cmd = connection.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = @"
                INSERT INTO spam_messages (id, date, name, email, phone, subject, message, is_read, spam_reason, created_at_utc)
                VALUES (@id, @date, @name, @email, @phone, @subject, @message, @is_read, @spam_reason, @created_at_utc)
                ON CONFLICT (id) DO NOTHING;
            ";
            cmd.Parameters.AddWithValue("id", msg.Id ?? Guid.NewGuid().ToString());
            cmd.Parameters.AddWithValue("date", msg.Date ?? DateTime.Now.ToString("dd.MM.yyyy HH:mm"));
            cmd.Parameters.AddWithValue("name", msg.Name ?? string.Empty);
            cmd.Parameters.AddWithValue("email", msg.Email ?? string.Empty);
            cmd.Parameters.AddWithValue("phone", msg.Phone ?? string.Empty);
            cmd.Parameters.AddWithValue("subject", msg.Subject ?? string.Empty);
            cmd.Parameters.AddWithValue("message", msg.Message ?? string.Empty);
            cmd.Parameters.AddWithValue("is_read", msg.IsRead);
            cmd.Parameters.AddWithValue("spam_reason", (object?)msg.SpamReason ?? DBNull.Value);
            cmd.Parameters.AddWithValue("created_at_utc", createdAtUtc);
            cmd.ExecuteNonQuery();
        }

        public List<MessageItem> GetAllSpamMessages()
        {
            var result = new List<MessageItem>();
            if (!TryInitialize()) return result;

            lock (_lock)
            {
                try
                {
                    using var connection = new NpgsqlConnection(_connectionString);
                    connection.Open();

                    using var cmd = connection.CreateCommand();
                    cmd.CommandText = @"
                        SELECT id, date, name, email, phone, subject, message, is_read, spam_reason
                        FROM spam_messages
                        ORDER BY created_at_utc DESC;
                    ";

                    using var reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        result.Add(ReadMessageItem(reader));
                    }
                    LastConnectionError = null;
                }
                catch (Exception ex)
                {
                    LastConnectionError = ex.Message;
                    _logger.LogError(ex, "PostgreSQL'den spam mesajları okunamadı.");
                }
            }
            return result;
        }

        public MessageItem? GetSpamMessageById(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || !TryInitialize()) return null;

            lock (_lock)
            {
                try
                {
                    using var connection = new NpgsqlConnection(_connectionString);
                    connection.Open();

                    using var cmd = connection.CreateCommand();
                    cmd.CommandText = @"
                        SELECT id, date, name, email, phone, subject, message, is_read, spam_reason
                        FROM spam_messages
                        WHERE id = @id
                        LIMIT 1;
                    ";
                    cmd.Parameters.AddWithValue("id", id);

                    using var reader = cmd.ExecuteReader();
                    if (reader.Read())
                    {
                        return ReadMessageItem(reader);
                    }
                }
                catch (Exception ex)
                {
                    LastConnectionError = ex.Message;
                    _logger.LogError(ex, "PostgreSQL'den spam mesajı alınamadı (ID: {Id}).", id);
                }
            }
            return null;
        }

        public void AddSpamMessage(MessageItem message)
        {
            if (!TryInitialize())
            {
                _logger.LogError("PostgreSQL bağlantısı olmadığı için spam mesajı kaydedilemedi: {Error}", LastConnectionError);
                return;
            }

            lock (_lock)
            {
                try
                {
                    using var connection = new NpgsqlConnection(_connectionString);
                    connection.Open();
                    InsertSpamInternal(connection, null, message, DateTime.UtcNow);
                    LastConnectionError = null;
                }
                catch (Exception ex)
                {
                    LastConnectionError = ex.Message;
                    _logger.LogError(ex, "PostgreSQL'e spam mesajı eklenemedi.");
                }
            }
        }

        public Task AddSpamMessageAsync(MessageItem message)
        {
            AddSpamMessage(message);
            return Task.CompletedTask;
        }

        public bool DeleteSpamMessage(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || !TryInitialize()) return false;

            lock (_lock)
            {
                try
                {
                    using var connection = new NpgsqlConnection(_connectionString);
                    connection.Open();

                    using var cmd = connection.CreateCommand();
                    cmd.CommandText = "DELETE FROM spam_messages WHERE id = @id;";
                    cmd.Parameters.AddWithValue("id", id);
                    return cmd.ExecuteNonQuery() > 0;
                }
                catch (Exception ex)
                {
                    LastConnectionError = ex.Message;
                    _logger.LogError(ex, "PostgreSQL'den spam mesajı silinemedi (ID: {Id}).", id);
                    return false;
                }
            }
        }

        public int ClearAllSpamMessages()
        {
            if (!TryInitialize()) return 0;

            lock (_lock)
            {
                try
                {
                    using var connection = new NpgsqlConnection(_connectionString);
                    connection.Open();

                    using var cmd = connection.CreateCommand();
                    cmd.CommandText = "DELETE FROM spam_messages;";
                    return cmd.ExecuteNonQuery();
                }
                catch (Exception ex)
                {
                    LastConnectionError = ex.Message;
                    _logger.LogError(ex, "PostgreSQL spam tablosu temizlenemedi.");
                    return 0;
                }
            }
        }

        public void ToggleRead(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || !TryInitialize()) return;

            lock (_lock)
            {
                try
                {
                    using var connection = new NpgsqlConnection(_connectionString);
                    connection.Open();

                    using var cmd = connection.CreateCommand();
                    cmd.CommandText = "UPDATE spam_messages SET is_read = NOT is_read WHERE id = @id;";
                    cmd.Parameters.AddWithValue("id", id);
                    cmd.ExecuteNonQuery();
                }
                catch (Exception ex)
                {
                    LastConnectionError = ex.Message;
                    _logger.LogError(ex, "PostgreSQL okundu durumu güncellenemedi (ID: {Id}).", id);
                }
            }
        }

        private static MessageItem ReadMessageItem(NpgsqlDataReader reader)
        {
            return new MessageItem
            {
                Id = reader.GetString(0),
                Date = reader.GetString(1),
                Name = reader.GetString(2),
                Email = reader.GetString(3),
                Phone = reader.GetString(4),
                Subject = reader.GetString(5),
                Message = reader.GetString(6),
                IsRead = reader.GetBoolean(7),
                IsSpam = true,
                SpamReason = reader.IsDBNull(8) ? null : reader.GetString(8)
            };
        }
    }
}
