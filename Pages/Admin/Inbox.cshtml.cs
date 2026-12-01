using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using HmKorozyon.Helpers;
using HmKorozyon.Models;

namespace HmKorozyon.Pages.Admin
{
    [Authorize]
    public class InboxModel : PageModel
    {
        private readonly IWebHostEnvironment _env;
        private readonly SpamDatabaseService _spamDb;

        public InboxModel(IWebHostEnvironment env, SpamDatabaseService spamDb)
        {
            _env = env;
            _spamDb = spamDb;
        }

        public List<MessageItem> AllMessages { get; set; } = new List<MessageItem>();
        public List<MessageItem> InboxMessages { get; set; } = new List<MessageItem>();
        public List<MessageItem> SpamMessages { get; set; } = new List<MessageItem>();

        // Geriye dönük uyumluluk için
        public List<MessageItem> Messages => InboxMessages;

        public string ActiveTab { get; set; } = "inbox";
        public int SpamCount { get; set; } = 0;
        public string? DbError => _spamDb.LastConnectionError;

        [TempData]
        public string? StatusMessage { get; set; }

        [TempData]
        public string? StatusType { get; set; } = "success";

        public void OnGet(string? tab)
        {
            ActiveTab = string.Equals(tab, "spam", StringComparison.OrdinalIgnoreCase) ? "spam" : "inbox";
            LoadMessages();
        }

        public IActionResult OnPostDelete(string id, string? tab)
        {
            if (string.Equals(tab, "spam", StringComparison.OrdinalIgnoreCase))
            {
                if (_spamDb.DeleteSpamMessage(id))
                {
                    StatusMessage = "Spam mesaj veritabanından kalıcı olarak silindi.";
                    StatusType = "success";
                }
            }
            else
            {
                LoadMessages();
                var msg = InboxMessages.Find(x => x.Id == id);
                if (msg != null)
                {
                    InboxMessages.Remove(msg);
                    SaveInboxMessages();
                    StatusMessage = "Mesaj başarıyla silindi.";
                    StatusType = "success";
                }
            }
            return RedirectToPage(new { tab = tab ?? "inbox" });
        }

        public IActionResult OnPostMarkNotSpam(string id)
        {
            var msg = _spamDb.GetSpamMessageById(id);
            if (msg != null)
            {
                LoadMessages();
                msg.IsSpam = false;
                msg.SpamReason = null;
                InboxMessages.Insert(0, msg);
                SaveInboxMessages();

                _spamDb.DeleteSpamMessage(id);

                StatusMessage = $"'{msg.Name}' tarafından gönderilen mesaj veritabanından çıkarılıp Gelen Kutusuna aktarıldı.";
                StatusType = "success";
            }
            return RedirectToPage(new { tab = "inbox" });
        }

        public IActionResult OnPostMarkSpam(string id)
        {
            LoadMessages();
            var msg = InboxMessages.Find(x => x.Id == id);
            if (msg != null)
            {
                msg.IsSpam = true;
                msg.SpamReason = "Yönetici tarafından işaretlendi";
                _spamDb.AddSpamMessage(msg);

                InboxMessages.Remove(msg);
                SaveInboxMessages();

                StatusMessage = "Mesaj Spam Kutusuna (Veritabanına) taşındı.";
                StatusType = "warning";
            }
            return RedirectToPage(new { tab = "spam" });
        }

        public IActionResult OnPostClearAllSpam()
        {
            int count = _spamDb.ClearAllSpamMessages();
            if (count > 0)
            {
                StatusMessage = $"Spam veritabanındaki {count} adet mesaj kalıcı olarak temizlendi.";
                StatusType = "success";
            }
            return RedirectToPage(new { tab = "spam" });
        }

        public IActionResult OnPostToggleRead(string id, string? tab)
        {
            if (string.Equals(tab, "spam", StringComparison.OrdinalIgnoreCase))
            {
                _spamDb.ToggleRead(id);
            }
            else
            {
                LoadMessages();
                var msg = InboxMessages.Find(x => x.Id == id);
                if (msg != null)
                {
                    msg.IsRead = !msg.IsRead;
                    SaveInboxMessages();
                }
            }
            return RedirectToPage(new { tab = tab ?? "inbox" });
        }

        private void LoadMessages()
        {
            var path = Path.Combine(_env.WebRootPath, "data", "messages.json");
            if (System.IO.File.Exists(path))
            {
                var json = System.IO.File.ReadAllText(path);
                var jsonMessages = JsonSerializer.Deserialize<List<MessageItem>>(json) ?? new List<MessageItem>();
                InboxMessages = jsonMessages.Where(m => !m.IsSpam).ToList();
            }
            else
            {
                InboxMessages = new List<MessageItem>();
            }

            SpamMessages = _spamDb.GetAllSpamMessages();
            AllMessages = InboxMessages.Concat(SpamMessages).ToList();
            SpamCount = SpamMessages.Count;
        }

        private void SaveInboxMessages()
        {
            var path = Path.Combine(_env.WebRootPath, "data", "messages.json");
            var options = new JsonSerializerOptions { WriteIndented = true };
            System.IO.File.WriteAllText(path, JsonSerializer.Serialize(InboxMessages, options));
        }
    }
}
