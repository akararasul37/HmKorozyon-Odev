using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR;
using HmKorozyon.Hubs;

using HmKorozyon.Helpers;
using HmKorozyon.Models;

namespace HmKorozyon.Pages
{
    public class ContactModel : PageModel
    {
        private static readonly byte[] FormSigningKey = RandomNumberGenerator.GetBytes(32);
        private readonly IWebHostEnvironment _env;
        private readonly IHubContext<MessageHub> _hubContext;
        private readonly Microsoft.Extensions.Configuration.IConfiguration _config;
        private readonly System.Net.Http.IHttpClientFactory _httpClientFactory;
        private readonly SpamDatabaseService _spamDb;

        // Basit ve güvenli IP Flood / Rate Limiter (Son 1 dakika içinde istekler)
        private static readonly ConcurrentDictionary<string, List<DateTime>> _rateLimitTracker = new();

        public ContactModel(IWebHostEnvironment env, IHubContext<MessageHub> hubContext, Microsoft.Extensions.Configuration.IConfiguration config, System.Net.Http.IHttpClientFactory httpClientFactory, SpamDatabaseService spamDb)
        {
            _env = env;
            _hubContext = hubContext;
            _config = config;
            _httpClientFactory = httpClientFactory;
            _spamDb = spamDb;
        }

        [BindProperty]
        public string Name { get; set; } = string.Empty;
        [BindProperty]
        public string Email { get; set; } = string.Empty;
        [BindProperty]
        public string Phone { get; set; } = string.Empty;
        [BindProperty]
        public string Subject { get; set; } = string.Empty;
        [BindProperty]
        public string Message { get; set; } = string.Empty;

        public string SuccessMessage { get; set; } = string.Empty;
        public string SecurityToken { get; set; } = string.Empty;

        public void OnGet()
        {
            SecurityToken = GenerateFormToken();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            SecurityToken = GenerateFormToken();

            if (!ModelState.IsValid)
            {
                return Page();
            }

            var clientIp = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

            bool isSpam = false;
            string? spamReason = null;

            // 1. KATMAN: IP Rate Limiting (Flood Koruması - 1 dakikada maks 3 form)
            if (IsRateLimited(clientIp))
            {
                isSpam = true;
                spamReason = "IP İstek Sıklığı (Flood Koruması)";
            }

            // 2. KATMAN: Gelişmiş Honeypot (Tuzak Alanları) Kontrolü
            var honeypotNew1 = Request.Form["b_check_field"].ToString();
            var honeypotNew2 = Request.Form["hp_company_title"].ToString();
            var honeypotOld1 = Request.Form["WebsiteUrl"].ToString();
            var honeypotOld2 = Request.Form["EmailConfirmation"].ToString();

            if (!string.IsNullOrWhiteSpace(honeypotNew1) || !string.IsNullOrWhiteSpace(honeypotNew2) ||
                !string.IsNullOrWhiteSpace(honeypotOld1) || !string.IsNullOrWhiteSpace(honeypotOld2))
            {
                isSpam = true;
                spamReason = "Tuzak Alanı (Honeypot Tetiklendi)";
            }

            // 3. KATMAN: Süre Doğrulaması (Time-based Challenge)
            var formToken = Request.Form["FormSecurityToken"].ToString();
            if (!ValidateFormToken(formToken, minSeconds: 2, maxHours: 48))
            {
                isSpam = true;
                spamReason = "Çok Hızlı Gönderim (< 2 sn) veya Oturum Süresi";
            }

            // 4. KATMAN: Spam İçerik, Bot Araçları (XEvil vb.) ve Kiril Alfabesi Filtresi
            if (IsSpamContent(Name, Email, Subject, Message))
            {
                isSpam = true;
                spamReason = "Şüpheli İçerik / Spam Anahtar Kelime";
            }

            // 5. KATMAN: Google reCAPTCHA Doğrulaması
            // Şüpheli bot olarak işaretlenmemiş gerçek ziyaretçilerde reCAPTCHA doğrulaması yapılır
            if (!isSpam)
            {
                var recaptchaResponse = Request.Form["g-recaptcha-response"].ToString();
                var secretKey = _config["Recaptcha:SecretKey"];

                bool recaptchaValid = false;
                if (!string.IsNullOrWhiteSpace(recaptchaResponse) && !string.IsNullOrWhiteSpace(secretKey))
                {
                    try
                    {
                        var client = _httpClientFactory.CreateClient();
                        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
                        {
                            ["secret"] = secretKey,
                            ["response"] = recaptchaResponse
                        });
                        using var response = await client.PostAsync("https://www.google.com/recaptcha/api/siteverify", form);
                        if (response.IsSuccessStatusCode)
                        {
                            var jsonString = await response.Content.ReadAsStringAsync();
                            var recaptchaResult = System.Text.Json.JsonDocument.Parse(jsonString);
                            if (recaptchaResult.RootElement.TryGetProperty("success", out var successProp))
                            {
                                recaptchaValid = successProp.GetBoolean();
                            }
                        }
                    }
                    catch
                    {
                        recaptchaValid = false;
                    }
                }

                if (!recaptchaValid)
                {
                    ModelState.AddModelError(string.Empty, "Lütfen robot olmadığınızı doğrulayın.");
                    return Page();
                }
            }

            // Tüm mesajlar (Spam olsun veya olmasın) SİSTEME KAYDEDİLİR - Hiçbir mesaj kaybolmaz!
            var newMessage = new MessageItem
            {
                Id = Guid.NewGuid().ToString(),
                Date = DateTime.Now.ToString("dd.MM.yyyy HH:mm"),
                Name = Name?.Trim() ?? string.Empty,
                Email = Email?.Trim() ?? string.Empty,
                Phone = Phone?.Trim() ?? string.Empty,
                Subject = Subject?.Trim() ?? string.Empty,
                Message = Message?.Trim() ?? string.Empty,
                IsRead = false,
                IsSpam = isSpam,
                SpamReason = isSpam ? spamReason : null
            };

            if (isSpam)
            {
                // Spam kutusuna düşen mesajlar yalnızca SQLite veritabanına kaydedilir
                await _spamDb.AddSpamMessageAsync(newMessage);
            }
            else
            {
                var path = Path.Combine(_env.WebRootPath, "data", "messages.json");
                List<MessageItem> messages;

                if (System.IO.File.Exists(path))
                {
                    var json = await System.IO.File.ReadAllTextAsync(path);
                    messages = JsonSerializer.Deserialize<List<MessageItem>>(json) ?? new List<MessageItem>();
                }
                else
                {
                    messages = new List<MessageItem>();
                }

                // Yeni mesaj en başa eklenir
                messages.Insert(0, newMessage);

                var options = new JsonSerializerOptions { WriteIndented = true };
                await System.IO.File.WriteAllTextAsync(path, JsonSerializer.Serialize(messages, options));
            }

            // Admin paneline gerçek zamanlı bildirim
            await _hubContext.Clients.All.SendAsync("ReceiveMessage", newMessage);

            SuccessMessage = "Mesajınız başarıyla gönderildi. En kısa sürede size dönüş yapacağız.";
            
            // Formu temizle
            Name = "";
            Email = "";
            Phone = "";
            Subject = "";
            Message = "";
            ModelState.Clear();

            return Page();
        }

        /// <summary>
        /// Formun açıldığı anı gizli anahtarla imzalar.
        /// </summary>
        private string GenerateFormToken()
        {
            long timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var secret = _config["Recaptcha:SecretKey"];
            using var hmac = new HMACSHA256(string.IsNullOrWhiteSpace(secret) ? FormSigningKey : Encoding.UTF8.GetBytes(secret));
            var hash = Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(timestamp.ToString())));
            return $"{timestamp}:{hash}";
        }

        /// <summary>
        /// Formun doldurulma süresini ve imzasını doğrular.
        /// </summary>
        private bool ValidateFormToken(string? token, int minSeconds = 2, int maxHours = 48)
        {
            if (string.IsNullOrWhiteSpace(token)) return false;
            var parts = token.Split(':');
            if (parts.Length != 2) return false;
            if (!long.TryParse(parts[0], out long formTime)) return false;

            var secret = _config["Recaptcha:SecretKey"];
            using var hmac = new HMACSHA256(string.IsNullOrWhiteSpace(secret) ? FormSigningKey : Encoding.UTF8.GetBytes(secret));
            var expectedHash = Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(formTime.ToString())));
            if (parts[1] != expectedHash) return false;

            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var diff = now - formTime;

            // Form 2 saniyeden daha hızlı gönderildiyse bot'tur
            if (diff < minSeconds) return false;

            // Form 48 saatten eski ise süresi dolmuştur
            if (diff > (maxHours * 3600)) return false;

            return true;
        }

        /// <summary>
        /// Spam kelimeler, XEvil ve benzeri bot araçları, linkler ve Kiril alfabesi denetimi yapar.
        /// </summary>
        private static bool IsSpamContent(string name, string email, string subject, string message)
        {
            var combined = $"{name} {email} {subject} {message}".ToLowerInvariant();

            // 1. Bilinen Bot / Spam / CAPTCHA Kırıcı İfadeleri
            string[] spamKeywords = new[]
            {
                "xevil", "2captcha", "rucaptcha", "anti-captcha", "death-by-captcha",
                "captcha kırıcı", "captcha solver", "openclaw", "recaptcha enterprize",
                "solvemedia", "bitcoinfaucet", "turnstile bypass", "cloud flare turnstile",
                "seo/smm", "xrumer", "gsa search", "skype/telegram", "telegram:", "t.me/",
                "whatsapp:", "casinobet", "slot online", "viagra", "cialis", "poker online",
                "fast indexing", "crypto bot", "porn", "adult content"
            };

            foreach (var keyword in spamKeywords)
            {
                if (combined.Contains(keyword)) return true;
            }

            // 2. Kiril (Rusça vb.) Alfabesi Karakter Kontrolü (Rus spam botları yoğun kullanır)
            int cyrillicCount = 0;
            foreach (char c in combined)
            {
                if ((c >= 0x0400 && c <= 0x04FF) || (c >= 0x0500 && c <= 0x052F))
                {
                    cyrillicCount++;
                    if (cyrillicCount >= 3) return true; // 3 veya daha fazla Kiril harfi varsa spam say
                }
            }

            // 3. HTML Etiketleri ve BBCode engelleme
            if (combined.Contains("<a ") || combined.Contains("href=") || combined.Contains("</a>") ||
                combined.Contains("<b>") || combined.Contains("[url=") || combined.Contains("[/url]") ||
                combined.Contains("<script") || combined.Contains("javascript:"))
            {
                return true;
            }

            // 4. Aşırı Link İçeriği (Mesajda birden fazla http:// veya https:// geçiyorsa)
            int linkMatches = Regex.Matches(combined, @"https?://").Count;
            if (linkMatches >= 2)
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// IP bazlı hızlı flood koruması (1 dakikada en fazla 3 form)
        /// </summary>
        private static bool IsRateLimited(string ip)
        {
            var now = DateTime.UtcNow;
            var timestamps = _rateLimitTracker.GetOrAdd(ip, _ => new List<DateTime>());

            lock (timestamps)
            {
                // 1 dakikadan eski kayıtları temizle
                timestamps.RemoveAll(t => (now - t).TotalMinutes > 1);

                if (timestamps.Count >= 3)
                {
                    return true; // Limit aşıldı
                }

                timestamps.Add(now);
                return false;
            }
        }
    }
}
