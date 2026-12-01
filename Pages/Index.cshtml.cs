using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Hosting;
using System.Collections.Generic;
using System.Linq; // For OrderBy
using HmKorozyon.Models;
using HmKorozyon.Pages.Admin;

namespace HmKorozyon.Pages;

    public class IndexModel : PageModel
    {
        private readonly ILogger<IndexModel> _logger;
        private readonly IWebHostEnvironment _env;

        public IndexModel(ILogger<IndexModel> logger, IWebHostEnvironment env)
        {
            _logger = logger;
            _env = env;
        }

        public List<SliderItem> Sliders { get; set; } = new List<SliderItem>();
        public List<ProductItem> Products { get; set; } = new List<ProductItem>();
        public List<ReferenceItem> References { get; set; } = new List<ReferenceItem>();

        public void OnGet()
        {
            var path = System.IO.Path.Combine(_env.WebRootPath, "data", "sliders.json");
            if (System.IO.File.Exists(path))
            {
                var json = System.IO.File.ReadAllText(path);
                Sliders = System.Text.Json.JsonSerializer.Deserialize<List<SliderItem>>(json) ?? new List<SliderItem>();
                Sliders = Sliders.OrderBy(s => s.OrderIndex).ToList();
            }

            var productsPath = System.IO.Path.Combine(_env.WebRootPath, "data", "products.json");
            if (System.IO.File.Exists(productsPath))
            {
                var json = System.IO.File.ReadAllText(productsPath);
                Products = System.Text.Json.JsonSerializer.Deserialize<List<ProductItem>>(json) ?? new List<ProductItem>();
                Products = Products.OrderBy(p => p.OrderIndex).ToList();
            }

            var refPath = System.IO.Path.Combine(_env.WebRootPath, "data", "references.json");
            if (System.IO.File.Exists(refPath))
            {
                var json = System.IO.File.ReadAllText(refPath);
                References = System.Text.Json.JsonSerializer.Deserialize<List<ReferenceItem>>(json)?.OrderBy(r => r.OrderIndex).ToList() ?? new List<ReferenceItem>();
            }
        }
    }
