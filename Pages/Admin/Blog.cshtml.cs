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
    public class BlogModel : PageModel
    {
        private readonly IWebHostEnvironment _env;

        public BlogModel(IWebHostEnvironment env)
        {
            _env = env;
        }

        [BindProperty(SupportsGet = true)]
        public string Action { get; set; } = "list"; // list, edit, add

        [BindProperty(SupportsGet = true)]
        public string EditId { get; set; } = string.Empty;

        public List<BlogItem> BlogPosts { get; set; } = new List<BlogItem>();
        
        [BindProperty]
        public BlogItem CurrentPost { get; set; } = new BlogItem();

        public void OnGet()
        {
            LoadData();

            if (Action == "edit" && !string.IsNullOrEmpty(EditId))
            {
                CurrentPost = BlogPosts.FirstOrDefault(p => p.Id == EditId) ?? new BlogItem();
            }
        }

        public async Task<IActionResult> OnPostSaveAsync(IFormFile? ImageFile)
        {
            LoadData();

            if (Action == "add")
            {
                CurrentPost.Id = Guid.NewGuid().ToString("N").Substring(0, 10);
                CurrentPost.CreatedAt = DateTime.Now;
            }

            string folderPath = Path.Combine(_env.WebRootPath, "images", "blog");
            if (!Directory.Exists(folderPath)) Directory.CreateDirectory(folderPath);

            if (ImageFile != null && ImageFile.Length > 0)
            {
                var fileName = $"{CurrentPost.Id}_{Path.GetFileName(ImageFile.FileName).Replace(" ", "")}";
                var filePath = Path.Combine(folderPath, fileName);
                
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await ImageFile.CopyToAsync(stream);
                }
                
                CurrentPost.ImagePath = $"/images/blog/{fileName}";
            }

            if (Action == "add")
            {
                BlogPosts.Add(CurrentPost);
            }
            else if (Action == "edit")
            {
                var existing = BlogPosts.FirstOrDefault(p => p.Id == CurrentPost.Id);
                if (existing != null)
                {
                    existing.Title = CurrentPost.Title;
                    existing.Title_EN = CurrentPost.Title_EN;
                    existing.Summary = CurrentPost.Summary;
                    existing.Summary_EN = CurrentPost.Summary_EN;
                    existing.Content = CurrentPost.Content;
                    existing.Content_EN = CurrentPost.Content_EN;
                    existing.IsPublished = CurrentPost.IsPublished;
                    if (!string.IsNullOrEmpty(CurrentPost.ImagePath))
                        existing.ImagePath = CurrentPost.ImagePath;
                }
            }

            SaveData();
            TempData["Message"] = "Blog yazısı başarıyla kaydedildi.";
            return RedirectToPage(new { Action = "list" });
        }
        
        public IActionResult OnPostDelete(string DeleteId)
        {
            LoadData();
            var item = BlogPosts.FirstOrDefault(p => p.Id == DeleteId);
            if(item != null)
            {
                BlogPosts.Remove(item);
                SaveData();
                TempData["Message"] = "Blog yazısı başarıyla silindi.";
            }
            return RedirectToPage(new { Action = "list" });
        }

        private void LoadData()
        {
            var path = Path.Combine(_env.WebRootPath, "data", "blog.json");
            if (System.IO.File.Exists(path))
            {
                var json = System.IO.File.ReadAllText(path);
                BlogPosts = JsonSerializer.Deserialize<List<BlogItem>>(json) ?? new List<BlogItem>();
            }
        }

        private void SaveData()
        {
            var jsonOptions = new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
            var path = Path.Combine(_env.WebRootPath, "data", "blog.json");
            var jsonString = JsonSerializer.Serialize(BlogPosts, jsonOptions);
            System.IO.File.WriteAllText(path, jsonString);
        }
    }
}
