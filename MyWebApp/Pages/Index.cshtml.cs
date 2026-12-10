using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MyWebApp.Pages;

public class IndexModel : PageModel
{
    public IActionResult OnGet()
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return RedirectToPage("/Login");
        }
        return User.FindFirst(ClaimTypes.Role)?.Value switch
        {
            "Student" => RedirectToPage("/Student/Dashboard"),
            "CompanyRep" => RedirectToPage("/Recruiter/Dashboard"),
            _ => RedirectToPage("/Admin/Overview")
        };
    }
}
