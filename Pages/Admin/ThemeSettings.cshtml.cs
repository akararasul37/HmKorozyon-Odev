using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Authorization;
using System.Text.Json;
using HmKorozyon.Models;

namespace HmKorozyon.Pages.Admin
{
    [Authorize]
    public class ThemeSettingsModel : PageModel
    {
        private readonly IWebHostEnvironment _env;

        public ThemeSettingsModel(IWebHostEnvironment env)
        {
            _env = env;
        }

        public ThemeSettingsData Settings { get; set; } = new ThemeSettingsData();

        [BindProperty]
        public string ActiveLight { get; set; } = string.Empty;

        [BindProperty]
        public string ActiveDark { get; set; } = string.Empty;

        [BindProperty]
        public ThemeModel EditTheme { get; set; } = new ThemeModel();

        public void OnGet()
        {
            LoadData();
            ActiveLight = Settings.ActiveLightThemeId;
            ActiveDark = Settings.ActiveDarkThemeId;
        }

        public IActionResult OnPostSaveActiveThemes()
        {
            LoadData();
            Settings.ActiveLightThemeId = ActiveLight;
            Settings.ActiveDarkThemeId = ActiveDark;
            SaveData();
            TempData["SuccessMessage"] = "Aktif temalar başarıyla güncellendi.";
            return RedirectToPage();
        }

        public IActionResult OnPostSetActiveTheme(string themeId, string themeType)
        {
            LoadData();
            var theme = Settings.Themes.FirstOrDefault(t => t.Id == themeId);
            if (theme != null)
            {
                if (themeType == "light")
                    Settings.ActiveLightThemeId = themeId;
                else
                    Settings.ActiveDarkThemeId = themeId;

                SaveData();
                TempData["SuccessMessage"] = $"\"{theme.Name}\" teması aktif olarak ayarlandı.";
            }
            return RedirectToPage();
        }

        public IActionResult OnPostSaveTheme()
        {
            LoadData();
            
            if (string.IsNullOrEmpty(EditTheme.Id))
            {
                EditTheme.Id = Guid.NewGuid().ToString("N");
                Settings.Themes.Add(EditTheme);
            }
            else
            {
                var existing = Settings.Themes.FirstOrDefault(t => t.Id == EditTheme.Id);
                if (existing != null)
                {
                    existing.Name = EditTheme.Name;
                    existing.Type = EditTheme.Type;
                    existing.Colors = EditTheme.Colors;
                }
                else
                {
                    Settings.Themes.Add(EditTheme);
                }
            }

            SaveData();
            TempData["SuccessMessage"] = "Tema başarıyla kaydedildi.";
            return RedirectToPage();
        }

        public IActionResult OnPostDuplicateTheme(string sourceId)
        {
            LoadData();
            var source = Settings.Themes.FirstOrDefault(t => t.Id == sourceId);
            if (source != null)
            {
                var json = JsonSerializer.Serialize(source.Colors);
                var clonedColors = JsonSerializer.Deserialize<ThemeColors>(json) ?? new ThemeColors();

                var newTheme = new ThemeModel
                {
                    Id = Guid.NewGuid().ToString("N"),
                    Name = source.Name + " (Kopya)",
                    Type = source.Type,
                    Colors = clonedColors
                };
                Settings.Themes.Add(newTheme);
                SaveData();
                TempData["SuccessMessage"] = $"\"{source.Name}\" teması kopyalandı.";
            }
            return RedirectToPage();
        }

        public IActionResult OnPostImportTheme(string importJson)
        {
            if (string.IsNullOrWhiteSpace(importJson))
            {
                TempData["ErrorMessage"] = "JSON verisi boş olamaz.";
                return RedirectToPage();
            }

            LoadData();
            try
            {
                var imported = JsonSerializer.Deserialize<ThemeModel>(importJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (imported != null)
                {
                    imported.Id = Guid.NewGuid().ToString("N");
                    if (string.IsNullOrEmpty(imported.Name)) imported.Name = "İçe Aktarılan Tema";
                    if (string.IsNullOrEmpty(imported.Type)) imported.Type = "light";
                    Settings.Themes.Add(imported);
                    SaveData();
                    TempData["SuccessMessage"] = $"\"{imported.Name}\" teması başarıyla içe aktarıldı.";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "JSON formatı geçersiz: " + ex.Message;
            }
            return RedirectToPage();
        }

        public IActionResult OnPostDeleteTheme(string deleteId)
        {
            LoadData();
            var theme = Settings.Themes.FirstOrDefault(t => t.Id == deleteId);
            if (theme != null && theme.Id != "default-light" && theme.Id != "default-dark")
            {
                Settings.Themes.Remove(theme);
                
                if (Settings.ActiveLightThemeId == deleteId)
                    Settings.ActiveLightThemeId = "default-light";
                if (Settings.ActiveDarkThemeId == deleteId)
                    Settings.ActiveDarkThemeId = "default-dark";
                    
                SaveData();
                TempData["SuccessMessage"] = "Tema silindi.";
            }
            return RedirectToPage();
        }

        public IActionResult OnGetExportTheme(string themeId)
        {
            LoadData();
            var theme = Settings.Themes.FirstOrDefault(t => t.Id == themeId);
            if (theme == null)
                return NotFound();

            var json = JsonSerializer.Serialize(theme, new JsonSerializerOptions { WriteIndented = true });
            var bytes = System.Text.Encoding.UTF8.GetBytes(json);
            return File(bytes, "application/json", $"theme_{theme.Name.Replace(" ", "_")}.json");
        }

        private void LoadData()
        {
            var path = Path.Combine(_env.WebRootPath, "data", "themes.json");
            if (System.IO.File.Exists(path))
            {
                var json = System.IO.File.ReadAllText(path);
                Settings = JsonSerializer.Deserialize<ThemeSettingsData>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new ThemeSettingsData();
            }
        }

        private void SaveData()
        {
            var path = Path.Combine(_env.WebRootPath, "data", "themes.json");
            var options = new JsonSerializerOptions { WriteIndented = true };
            var json = JsonSerializer.Serialize(Settings, options);
            System.IO.File.WriteAllText(path, json);
        }
    }
}
