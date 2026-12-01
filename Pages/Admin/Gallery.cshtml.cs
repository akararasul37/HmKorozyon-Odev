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
using HmKorozyon.Models;
using System.Threading.Tasks;

namespace HmKorozyon.Pages.Admin
{
    [Authorize]
    public class GalleryModel : PageModel
    {
        private readonly IWebHostEnvironment _env;

        public GalleryModel(IWebHostEnvironment env)
        {
            _env = env;
        }

        public List<GalleryItem> GalleryItems { get; set; } = new List<GalleryItem>();

        [BindProperty]
        public GalleryItem NewItem { get; set; } = new GalleryItem();

        public void OnGet()
        {
            LoadData();
        }

        public async Task<IActionResult> OnPostAddAsync(IFormFile ImageFile)
        {
            LoadData();

            if (ImageFile != null && ImageFile.Length > 0)
            {
                NewItem.Id = Guid.NewGuid().ToString("N").Substring(0, 10);
                NewItem.CreatedAt = DateTime.Now;

                string folderPath = Path.Combine(_env.WebRootPath, "images", "gallery");
                if (!Directory.Exists(folderPath)) Directory.CreateDirectory(folderPath);

                var fileName = $"{NewItem.Id}_{Path.GetFileName(ImageFile.FileName).Replace(" ", "")}";
                var filePath = Path.Combine(folderPath, fileName);
                
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await ImageFile.CopyToAsync(stream);
                }
                
                NewItem.ImagePath = $"/images/gallery/{fileName}";
                
                GalleryItems.Add(NewItem);
                SaveData();
                TempData["Message"] = "Görsel başarıyla eklendi.";
            }
            else
            {
                TempData["Error"] = "Lütfen bir görsel seçin.";
            }

            return RedirectToPage();
        }

        public IActionResult OnPostDelete(string DeleteId)
        {
            LoadData();
            var item = GalleryItems.FirstOrDefault(p => p.Id == DeleteId);
            if(item != null)
            {
                GalleryItems.Remove(item);
                SaveData();
                TempData["Message"] = "Görsel başarıyla silindi.";
            }
            return RedirectToPage();
        }

        private void LoadData()
        {
            var path = Path.Combine(_env.WebRootPath, "data", "gallery.json");
            if (System.IO.File.Exists(path))
            {
                var json = System.IO.File.ReadAllText(path);
                GalleryItems = JsonSerializer.Deserialize<List<GalleryItem>>(json) ?? new List<GalleryItem>();
            }
        }

        private void SaveData()
        {
            var jsonOptions = new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
            var path = Path.Combine(_env.WebRootPath, "data", "gallery.json");
            var jsonString = JsonSerializer.Serialize(GalleryItems, jsonOptions);
            System.IO.File.WriteAllText(path, jsonString);
        }
    }
}
