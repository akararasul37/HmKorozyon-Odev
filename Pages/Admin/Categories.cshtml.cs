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
    public class CategoriesModel : PageModel
    {
        private readonly IWebHostEnvironment _env;

        public CategoriesModel(IWebHostEnvironment env)
        {
            _env = env;
        }

        [BindProperty(SupportsGet = true)]
        public string Action { get; set; } = "list"; // list, edit, add

        [BindProperty(SupportsGet = true)]
        public string EditId { get; set; } = string.Empty;

        [BindProperty(SupportsGet = true)]
        public string? ParentId { get; set; }

        public List<CategoryItem> Categories { get; set; } = new List<CategoryItem>();
        
        [BindProperty]
        public CategoryItem CurrentCategory { get; set; } = new CategoryItem();

        public void OnGet()
        {
            LoadData();

            if (Action == "edit" && !string.IsNullOrEmpty(EditId))
            {
                CurrentCategory = Categories.FirstOrDefault(c => c.Id == EditId) ?? new CategoryItem();
            }
            else if (Action == "add" && !string.IsNullOrEmpty(ParentId))
            {
                CurrentCategory.ParentCategoryId = ParentId;
            }
        }

        public IActionResult OnPostSave()
        {
            LoadData();

            if (Action == "add")
            {
                // Simple ID slugification or just use the name as ID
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
                    existing.ParentCategoryId = CurrentCategory.ParentCategoryId;
                }
            }

            SaveData();
            TempData["Message"] = "Kategori başarıyla kaydedildi.";
            return RedirectToPage(new { Action = "list" });
        }
        
        public IActionResult OnPostDelete(string DeleteId)
        {
            LoadData();
            var item = Categories.FirstOrDefault(c => c.Id == DeleteId);
            if(item != null)
            {
                Categories.Remove(item);
                
                // Update associated products to 'uncategorized'
                UpdateProductsCategory(DeleteId, "uncategorized");
                
                SaveData();
                TempData["Message"] = "Kategori başarıyla silindi. Bu kategoriye ait ürünler 'Belirlenmemiş' olarak güncellendi.";
            }
            return RedirectToPage(new { Action = "list" });
        }

        private void LoadData()
        {
            var path = Path.Combine(_env.WebRootPath, "data", "categories.json");
            if (System.IO.File.Exists(path))
            {
                var json = System.IO.File.ReadAllText(path);
                Categories = JsonSerializer.Deserialize<List<CategoryItem>>(json) ?? new List<CategoryItem>();
            }
        }

        private void SaveData()
        {
            var jsonOptions = new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
            var path = Path.Combine(_env.WebRootPath, "data", "categories.json");
            var jsonString = JsonSerializer.Serialize(Categories, jsonOptions);
            System.IO.File.WriteAllText(path, jsonString);
        }
        
        private void UpdateProductsCategory(string oldCategoryId, string newCategoryId)
        {
            var productsPath = Path.Combine(_env.WebRootPath, "data", "products.json");
            if (System.IO.File.Exists(productsPath))
            {
                var json = System.IO.File.ReadAllText(productsPath);
                var products = JsonSerializer.Deserialize<List<ProductItem>>(json) ?? new List<ProductItem>();
                
                bool changed = false;
                foreach(var p in products.Where(p => p.Category == oldCategoryId))
                {
                    p.Category = newCategoryId;
                    changed = true;
                }
                
                if(changed)
                {
                    var jsonOptions = new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
                    var jsonString = JsonSerializer.Serialize(products, jsonOptions);
                    System.IO.File.WriteAllText(productsPath, jsonString);
                }
            }
        }
    }
}
