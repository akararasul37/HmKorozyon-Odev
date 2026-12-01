using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Authorization;

namespace HmKorozyon.Pages.Admin
{
    [Authorize]
    public class ProductPreviewModel : PageModel
    {
        public void OnGet()
        {
        }
    }
}
