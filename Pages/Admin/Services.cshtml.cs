using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using HmKorozyon.Models;

namespace HmKorozyon.Pages.Admin
{
    [Authorize]
    public class ServicesModel : PageModel
    {
        private readonly IWebHostEnvironment _env;

        public ServicesModel(IWebHostEnvironment env)
        {
            _env = env;
        }

        [BindProperty(SupportsGet = true)]
        public string Action { get; set; } = "list"; // list, edit, add

        [BindProperty(SupportsGet = true)]
        public string EditId { get; set; } = string.Empty;

        public List<ServiceItem> Services { get; set; } = new List<ServiceItem>();
        public List<ServiceCategoryItem> Categories { get; set; } = new List<ServiceCategoryItem>();
        
        [BindProperty]
        public ServiceItem CurrentService { get; set; } = new ServiceItem();

        public void OnGet()
        {
            LoadData();

            if (Action == "edit" && !string.IsNullOrEmpty(EditId))
            {
                CurrentService = Services.FirstOrDefault(s => s.Id == EditId) ?? new ServiceItem();
            }
        }

        public async Task<IActionResult> OnPostSaveAsync(IFormFile ImageFile)
        {
            LoadData();

            if (Action == "add")
            {
                CurrentService.Id = Guid.NewGuid().ToString("N").Substring(0, 10);
                CurrentService.IsDynamic = true;
                CurrentService.LinkUrl = $"/Hizmet/{CurrentService.Id}";
            }

            // Define custom path for dynamic images
            string folderPath = Path.Combine(_env.WebRootPath, "images", "dynamic_services");
            if (!Directory.Exists(folderPath)) Directory.CreateDirectory(folderPath);

            if (ImageFile != null && ImageFile.Length > 0)
            {
                var fileName = $"{CurrentService.Id}_{Path.GetFileName(ImageFile.FileName).Replace(" ", "")}";
                var filePath = Path.Combine(folderPath, fileName);
                
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await ImageFile.CopyToAsync(stream);
                }
                
                CurrentService.ImagePath = $"/images/dynamic_services/{fileName}";
            }

            if (Action == "add")
            {
                Services.Add(CurrentService);
            }
            else if (Action == "edit")
            {
                var existing = Services.FirstOrDefault(s => s.Id == CurrentService.Id);
                if (existing != null)
                {
                    existing.Name = CurrentService.Name;
                    existing.Name_EN = CurrentService.Name_EN;
                    existing.Description = CurrentService.Description;
                    existing.Description_EN = CurrentService.Description_EN;
                    if (!string.IsNullOrEmpty(CurrentService.ImagePath))
                        existing.ImagePath = CurrentService.ImagePath;
                    if (!string.IsNullOrEmpty(CurrentService.IconClass))
                        existing.IconClass = CurrentService.IconClass;
                    existing.PageContent = CurrentService.PageContent;
                    existing.PageContent_EN = CurrentService.PageContent_EN;
                    existing.Category = CurrentService.Category;
                }
            }

            SaveData();
            TempData["Message"] = "Hizmet başarıyla kaydedildi.";
            return RedirectToPage(new { Action = "list" });
        }
        
        public IActionResult OnPostDelete(string DeleteId)
        {
            LoadData();
            var item = Services.FirstOrDefault(s => s.Id == DeleteId);
            if(item != null && item.IsDynamic)
            {
                Services.Remove(item);
                SaveData();
                TempData["Message"] = "Hizmet başarıyla silindi.";
            }
            return RedirectToPage(new { Action = "list" });
        }

        private void LoadData()
        {
            var path = Path.Combine(_env.WebRootPath, "data", "services.json");
            if (System.IO.File.Exists(path))
            {
                var json = System.IO.File.ReadAllText(path);
                Services = JsonSerializer.Deserialize<List<ServiceItem>>(json) ?? new List<ServiceItem>();
            }

            var catPath = Path.Combine(_env.WebRootPath, "data", "service_categories.json");
            if (System.IO.File.Exists(catPath))
            {
                var catJson = System.IO.File.ReadAllText(catPath);
                Categories = JsonSerializer.Deserialize<List<ServiceCategoryItem>>(catJson) ?? new List<ServiceCategoryItem>();
            }
        }

        private void SaveData()
        {
            var jsonOptions = new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
            var path = Path.Combine(_env.WebRootPath, "data", "services.json");
            var jsonString = JsonSerializer.Serialize(Services, jsonOptions);
            System.IO.File.WriteAllText(path, jsonString);
        }
    }
}
