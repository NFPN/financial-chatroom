using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using FinancialChatRoom.Infrastructure.Entities;

namespace FinancialChatRoom.Web.Pages.Account;

public class LogoutModel(SignInManager<ApplicationUser> signInManager) : PageModel
{
    /// <summary>
    /// GET-based logout: acceptable for a chatroom application.
    /// Signs out the user and redirects to the login page.
    /// </summary>
    public async Task<IActionResult> OnGetAsync()
    {
        await signInManager.SignOutAsync();
        return Redirect("/account/login");
    }
}
