using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using HmKorozyon.Models;

namespace HmKorozyon.Pages
{
    public class GalleryModel : PageModel
    {
        private readonly IWebHostEnvironment _env;

        public GalleryModel(IWebHostEnvironment env)
        {
            _env = env;
        }

        public List<GalleryItem> GalleryItems { get; set; } = new List<GalleryItem>();

        public void OnGet()
        {
            var path = Path.Combine(_env.WebRootPath, "data", "gallery.json");
            if (System.IO.File.Exists(path))
            {
                var json = System.IO.File.ReadAllText(path);
                GalleryItems = JsonSerializer.Deserialize<List<GalleryItem>>(json) ?? new List<GalleryItem>();
                GalleryItems = GalleryItems.OrderByDescending(x => x.CreatedAt).ToList();
            }
        }
    }
}
