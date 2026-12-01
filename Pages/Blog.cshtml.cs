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
    public class BlogModel : PageModel
    {
        private readonly IWebHostEnvironment _env;

        public BlogModel(IWebHostEnvironment env)
        {
            _env = env;
        }

        public List<BlogItem> BlogPosts { get; set; } = new List<BlogItem>();

        public void OnGet()
        {
            var path = Path.Combine(_env.WebRootPath, "data", "blog.json");
            if (System.IO.File.Exists(path))
            {
                var json = System.IO.File.ReadAllText(path);
                var allPosts = JsonSerializer.Deserialize<List<BlogItem>>(json) ?? new List<BlogItem>();
                BlogPosts = allPosts.Where(p => p.IsPublished).OrderByDescending(p => p.CreatedAt).ToList();
            }
        }
    }
}
