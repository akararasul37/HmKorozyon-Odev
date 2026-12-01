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
    public class UrunModel : PageModel
    {
        private readonly IWebHostEnvironment _env;

        public UrunModel(IWebHostEnvironment env)
        {
            _env = env;
        }

        public ProductItem? Product { get; set; }

        public IActionResult OnGet(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return RedirectToPage("/Products");
            }

            var path = Path.Combine(_env.WebRootPath, "data", "products.json");
            if (System.IO.File.Exists(path))
            {
                var json = System.IO.File.ReadAllText(path);
                var products = JsonSerializer.Deserialize<List<ProductItem>>(json) ?? new List<ProductItem>();
                
                Product = products.FirstOrDefault(p => p.Id == id);
            }

            if (Product == null)
            {
                return RedirectToPage("/Products");
            }

            return Page();
        }
    }
}
