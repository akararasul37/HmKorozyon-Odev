using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using HmKorozyon.Models;

namespace HmKorozyon.Pages.Admin
{
    [Authorize]
    public class ServiceCategoriesModel : PageModel
    {
        private readonly IWebHostEnvironment _env;

        public ServiceCategoriesModel(IWebHostEnvironment env)
        {
            _env = env;
        }

        [BindProperty(SupportsGet = true)]
        public string Action { get; set; } = "list"; // list, edit, add

        [BindProperty(SupportsGet = true)]
        public string EditId { get; set; } = string.Empty;

        public List<ServiceCategoryItem> Categories { get; set; } = new List<ServiceCategoryItem>();
        
        [BindProperty]
        public ServiceCategoryItem CurrentCategory { get; set; } = new ServiceCategoryItem();

        public void OnGet()
        {
            LoadData();

            if (Action == "edit" && !string.IsNullOrEmpty(EditId))
            {
                CurrentCategory = Categories.FirstOrDefault(c => c.Id == EditId) ?? new ServiceCategoryItem();
            }
        }

        public IActionResult OnPostSave()
        {
            LoadData();

            if (Action == "add")
            {
                if (string.IsNullOrEmpty(CurrentCategory.Id))
                {
                    CurrentCategory.Id = Guid.NewGuid().ToString("N").Substring(0, 8);
                }
                Categories.Add(CurrentCategory);
            }
            else if (Action == "edit")
            {
                var existing = Categories.FirstOrDefault(c => c.Id == CurrentCategory.Id);
                if (existing != null)
                {
                    existing.Name = CurrentCategory.Name;
                    existing.Name_EN = CurrentCategory.Name_EN;
                    existing.IconClass = CurrentCategory.IconClass;
                }
            }

            SaveData();
            TempData["Message"] = "Hizmet kategorisi başarıyla kaydedildi.";
            return RedirectToPage(new { Action = "list" });
        }
        
        public IActionResult OnPostDelete(string DeleteId)
        {
            LoadData();
            var item = Categories.FirstOrDefault(c => c.Id == DeleteId);
            if(item != null)
            {
                Categories.Remove(item);
                
                // Update associated services to 'uncategorized'
                UpdateServicesCategory(DeleteId, "uncategorized");
                
                SaveData();
                TempData["Message"] = "Hizmet kategorisi başarıyla silindi. Bu kategoriye ait hizmetler 'Belirlenmemiş' olarak güncellendi.";
            }
            return RedirectToPage(new { Action = "list" });
        }

        private void LoadData()
        {
            var path = Path.Combine(_env.WebRootPath, "data", "service_categories.json");
            if (System.IO.File.Exists(path))
            {
                var json = System.IO.File.ReadAllText(path);
                Categories = JsonSerializer.Deserialize<List<ServiceCategoryItem>>(json) ?? new List<ServiceCategoryItem>();
            }
        }

        private void SaveData()
        {
            var jsonOptions = new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
            var path = Path.Combine(_env.WebRootPath, "data", "service_categories.json");
            var jsonString = JsonSerializer.Serialize(Categories, jsonOptions);
            System.IO.File.WriteAllText(path, jsonString);
        }
        
        private void UpdateServicesCategory(string oldCategoryId, string newCategoryId)
        {
            var servicesPath = Path.Combine(_env.WebRootPath, "data", "services.json");
            if (System.IO.File.Exists(servicesPath))
            {
                var json = System.IO.File.ReadAllText(servicesPath);
                var services = JsonSerializer.Deserialize<List<ServiceItem>>(json) ?? new List<ServiceItem>();
                
                bool changed = false;
                foreach(var s in services.Where(s => s.Category == oldCategoryId))
                {
                    s.Category = newCategoryId;
                    changed = true;
                }
                
                if(changed)
                {
                    var jsonOptions = new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
                    var jsonString = JsonSerializer.Serialize(services, jsonOptions);
                    System.IO.File.WriteAllText(servicesPath, jsonString);
                }
            }
        }
    }
}
