using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using HmKorozyon.Models;

namespace HmKorozyon.Pages
{
    public class ProductsModel : PageModel
    {
        private readonly IWebHostEnvironment _env;

        public ProductsModel(IWebHostEnvironment env)
        {
            _env = env;
        }

        public List<ProductItem> Products { get; set; } = new List<ProductItem>();
        public List<CategoryItem> Categories { get; set; } = new List<CategoryItem>();
        
        [BindProperty(SupportsGet = true)]
        public string? CategoryId { get; set; }

        public void OnGet()
        {
            var catPath = Path.Combine(_env.WebRootPath, "data", "categories.json");
            if (System.IO.File.Exists(catPath))
            {
                var catJson = System.IO.File.ReadAllText(catPath);
                Categories = JsonSerializer.Deserialize<List<CategoryItem>>(catJson) ?? new List<CategoryItem>();
            }

            var path = Path.Combine(_env.WebRootPath, "data", "products.json");
            if (System.IO.File.Exists(path))
            {
                var json = System.IO.File.ReadAllText(path);
                Products = JsonSerializer.Deserialize<List<ProductItem>>(json) ?? new List<ProductItem>();
                Products = Products.OrderBy(p => p.OrderIndex).ToList();
            }
        }
    }
}
