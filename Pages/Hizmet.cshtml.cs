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
    public class HizmetModel : PageModel
    {
        private readonly IWebHostEnvironment _env;

        public HizmetModel(IWebHostEnvironment env)
        {
            _env = env;
        }

        public ServiceItem? Service { get; set; }

        public IActionResult OnGet(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return RedirectToPage("/Services");
            }

            var path = Path.Combine(_env.WebRootPath, "data", "services.json");
            if (System.IO.File.Exists(path))
            {
                var json = System.IO.File.ReadAllText(path);
                var services = JsonSerializer.Deserialize<List<ServiceItem>>(json);
                Service = services?.FirstOrDefault(s => s.Id == id);
            }

            if (Service == null)
            {
                return RedirectToPage("/Services");
            }

            return Page();
        }
    }
}
