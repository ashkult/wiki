using DocsWiki.Data;
using DocsWiki.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DocsWiki.Pages.Account;

[AllowAnonymous]
public class LoginModel(SignInManager<AppUser> signIn) : PageModel
{
    [BindProperty] public string? Email { get; set; }
    [BindProperty] public string? Password { get; set; }
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }
    public string? Error { get; set; }

    public async Task<IActionResult> OnPostAsync()
    {
        // Password — это хеш, посчитанный браузером; открытый пароль на сервер не приходит
        if (!ClientHash.IsValid(Password))
        {
            Error = "Не удалось защитить пароль. Включите JavaScript и откройте сайт по HTTPS или http://localhost.";
            return Page();
        }
        var r = await signIn.PasswordSignInAsync((Email ?? "").Trim(), Password!, false, lockoutOnFailure: true);
        if (r.Succeeded)
            return !string.IsNullOrEmpty(ReturnUrl) && Url.IsLocalUrl(ReturnUrl) ? LocalRedirect(ReturnUrl) : Redirect("/");
        Error = r.IsLockedOut ? "Учётная запись заблокирована или временно заблокирована после неудачных попыток входа." : "Неверный email или пароль.";
        return Page();
    }
}
