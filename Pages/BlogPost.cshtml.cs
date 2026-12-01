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
    public class BlogPostModel : PageModel
    {
        private readonly IWebHostEnvironment _env;

        public BlogPostModel(IWebHostEnvironment env)
        {
            _env = env;
        }

        public BlogItem Post { get; set; } = default!;
        public List<BlogItem> RecentPosts { get; set; } = new List<BlogItem>();

        public IActionResult OnGet(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return RedirectToPage("/Blog");
            }

            var path = Path.Combine(_env.WebRootPath, "data", "blog.json");
            if (System.IO.File.Exists(path))
            {
                var json = System.IO.File.ReadAllText(path);
                var allPosts = JsonSerializer.Deserialize<List<BlogItem>>(json) ?? new List<BlogItem>();
                
                Post = allPosts.FirstOrDefault(p => p.Id == id && p.IsPublished)!;
                
                if (Post == null)
                {
                    return RedirectToPage("/Blog");
                }

                RecentPosts = allPosts.Where(p => p.IsPublished && p.Id != id)
                                      .OrderByDescending(p => p.CreatedAt)
                                      .Take(3)
                                      .ToList();
            }
            else
            {
                return RedirectToPage("/Blog");
            }

            return Page();
        }
    }
}
