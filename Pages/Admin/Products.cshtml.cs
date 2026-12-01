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
    public class ProductsModel : PageModel
    {
        private readonly IWebHostEnvironment _env;

        public ProductsModel(IWebHostEnvironment env)
        {
            _env = env;
        }

        [BindProperty(SupportsGet = true)]
        public string Action { get; set; } = "list"; // list, edit, add

        [BindProperty(SupportsGet = true)]
        public string EditId { get; set; } = string.Empty;

        public List<ProductItem> Products { get; set; } = new List<ProductItem>();
        public List<CategoryItem> Categories { get; set; } = new List<CategoryItem>();
        
        [BindProperty]
        public ProductItem CurrentProduct { get; set; } = new ProductItem();

        public void OnGet()
        {
            LoadData();

            if (Action == "edit" && !string.IsNullOrEmpty(EditId))
            {
                CurrentProduct = Products.FirstOrDefault(p => p.Id == EditId) ?? new ProductItem();
            }
        }

        public async Task<IActionResult> OnPostSaveAsync(IFormFile? ImageFile, IFormFile? DataSheetFile)
        {
            LoadData();

            if (Action == "add")
            {
                CurrentProduct.Id = Guid.NewGuid().ToString("N").Substring(0, 10);
                CurrentProduct.IsDynamic = true;
                CurrentProduct.LinkUrl = $"/Urun/{CurrentProduct.Id}";
            }

            // Define custom path for dynamic images
            string folderPath = Path.Combine(_env.WebRootPath, "images", "dynamic_products");
            if (!Directory.Exists(folderPath)) Directory.CreateDirectory(folderPath);

            if (ImageFile != null && ImageFile.Length > 0)
            {
                var fileName = $"{CurrentProduct.Id}_{Path.GetFileName(ImageFile.FileName).Replace(" ", "")}";
                var filePath = Path.Combine(folderPath, fileName);
                
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await ImageFile.CopyToAsync(stream);
                }
                
                CurrentProduct.ImagePath = $"/images/dynamic_products/{fileName}";
            }

            string pdfFolderPath = Path.Combine(_env.WebRootPath, "pdf", "datasheets");
            if (!Directory.Exists(pdfFolderPath)) Directory.CreateDirectory(pdfFolderPath);

            if (DataSheetFile != null && DataSheetFile.Length > 0)
            {
                var pdfName = $"{CurrentProduct.Id}_{Path.GetFileName(DataSheetFile.FileName).Replace(" ", "")}";
                var pdfPath = Path.Combine(pdfFolderPath, pdfName);
                
                using (var stream = new FileStream(pdfPath, FileMode.Create))
                {
                    await DataSheetFile.CopyToAsync(stream);
                }
                
                CurrentProduct.DataSheetPath = $"/pdf/datasheets/{pdfName}";
            }

            if (Action == "add")
            {
                Products.Add(CurrentProduct);
            }
            else if (Action == "edit")
            {
                var existing = Products.FirstOrDefault(p => p.Id == CurrentProduct.Id);
                if (existing != null)
                {
                    existing.Name = CurrentProduct.Name;
                    existing.Name_EN = CurrentProduct.Name_EN;
                    existing.Description = CurrentProduct.Description;
                    existing.Description_EN = CurrentProduct.Description_EN;
                    existing.IconClass = CurrentProduct.IconClass;
                    existing.Category = CurrentProduct.Category;
                    existing.PageContent = CurrentProduct.PageContent;
                    existing.PageContent_EN = CurrentProduct.PageContent_EN;
                    existing.OrderIndex = CurrentProduct.OrderIndex;

                    if (!string.IsNullOrEmpty(CurrentProduct.ImagePath))
                        existing.ImagePath = CurrentProduct.ImagePath;
                    if (!string.IsNullOrEmpty(CurrentProduct.DataSheetPath))
                        existing.DataSheetPath = CurrentProduct.DataSheetPath;
                }
            }

            SaveData();
            TempData["Message"] = "Ürün başarıyla kaydedildi.";
            return RedirectToPage(new { Action = "list" });
        }
        
        public IActionResult OnPostDelete(string DeleteId)
        {
            LoadData();
            var item = Products.FirstOrDefault(p => p.Id == DeleteId);
            if(item != null && item.IsDynamic)
            {
                Products.Remove(item);
                SaveData();
                TempData["Message"] = "Dinamik ürün başarıyla silindi.";
            }
            return RedirectToPage(new { Action = "list" });
        }

        private void LoadData()
        {
            var path = Path.Combine(_env.WebRootPath, "data", "products.json");
            if (System.IO.File.Exists(path))
            {
                var json = System.IO.File.ReadAllText(path);
                Products = JsonSerializer.Deserialize<List<ProductItem>>(json) ?? new List<ProductItem>();
                Products = Products.OrderBy(p => p.OrderIndex).ToList();
            }

            var catPath = Path.Combine(_env.WebRootPath, "data", "categories.json");
            if (System.IO.File.Exists(catPath))
            {
                var catJson = System.IO.File.ReadAllText(catPath);
                Categories = JsonSerializer.Deserialize<List<CategoryItem>>(catJson) ?? new List<CategoryItem>();
            }
        }

        private void SaveData()
        {
            var jsonOptions = new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
            var path = Path.Combine(_env.WebRootPath, "data", "products.json");
            var jsonString = JsonSerializer.Serialize(Products, jsonOptions);
            System.IO.File.WriteAllText(path, jsonString);
        }
    }
}
