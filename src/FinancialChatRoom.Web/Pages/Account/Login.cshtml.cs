using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using FinancialChatRoom.Infrastructure.Entities;

namespace FinancialChatRoom.Web.Pages.Account;

[AllowAnonymous]
public class LoginModel(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager) : PageModel
{
    // ── Login ─────────────────────────────────────────────────────────────────
    [BindProperty] public string LoginUsername { get; set; } = "";
    [BindProperty] public string LoginPassword { get; set; } = "";
    public string LoginError { get; set; } = "";

    // ── Register ──────────────────────────────────────────────────────────────
    [BindProperty] public string RegUsername { get; set; } = "";
    [BindProperty] public string RegEmail { get; set; } = "";
    [BindProperty] public string RegPassword { get; set; } = "";
    public string RegError { get; set; } = "";
    public string RegSuccess { get; set; } = "";

    /// <summary>Which tab to show on re-render after a POST.</summary>
    public string ActiveTab { get; set; } = "login";

    public IActionResult OnGet()
    {
        if (User.Identity?.IsAuthenticated == true)
            return Redirect("/chat");
        return Page();
    }

    public async Task<IActionResult> OnPostLoginAsync()
    {
        if (string.IsNullOrWhiteSpace(LoginUsername) || string.IsNullOrWhiteSpace(LoginPassword))
        {
            LoginError = "Username and password are required.";
            return Page();
        }

        var result = await signInManager.PasswordSignInAsync(
            LoginUsername, LoginPassword, isPersistent: true, lockoutOnFailure: false);

        if (result.Succeeded)
            return Redirect(Url.Content("~/chat"));

        LoginError = "Invalid username or password.";
        return Page();
    }

    public async Task<IActionResult> OnPostRegisterAsync()
    {
        ActiveTab = "register";

        if (string.IsNullOrWhiteSpace(RegUsername) || string.IsNullOrWhiteSpace(RegEmail) || string.IsNullOrWhiteSpace(RegPassword))
        {
            RegError = "All fields are required.";
            return Page();
        }

        var user = new ApplicationUser { UserName = RegUsername, Email = RegEmail };
        var result = await userManager.CreateAsync(user, RegPassword);

        if (result.Succeeded)
        {
            RegSuccess = "Account created! Please log in.";
            ActiveTab = "login";
            LoginUsername = RegUsername;
            return Page();
        }

        RegError = string.Join(" ", result.Errors.Select(e => e.Description));
        return Page();
    }
}
