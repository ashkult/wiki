using DocsWiki.Data;
using DocsWiki.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DocsWiki.Pages.Admin;

/// <summary>Управление пользователями. Только администратор. Пароль приходит уже как хеш из браузера (см. ClientHash) и дополнительно хешируется Identity.</summary>
[Authorize(Roles = Roles.Admin)]
public class UsersModel(UserManager<AppUser> um) : PageModel
{
    public record Row(string Id, string Email, string Role, bool Locked, bool IsMe);
    public List<Row> Rows { get; set; } = new();
    [TempData] public string? Flash { get; set; }
    [TempData] public string? FlashError { get; set; }

    public async Task OnGetAsync()
    {
        var me = um.GetUserId(User);
        var list = await um.Users.AsNoTracking().OrderBy(u => u.Email).ToListAsync();
        foreach (var u in list)
        {
            var roles = await um.GetRolesAsync(u);
            Rows.Add(new Row(u.Id, u.Email ?? u.UserName ?? "", roles.FirstOrDefault() ?? Roles.Reader,
                u.LockoutEnd > DateTimeOffset.UtcNow, u.Id == me));
        }
    }

    private IActionResult Fail(string m) { FlashError = m; return RedirectToPage(); }
    private IActionResult Done(string m) { Flash = m; return RedirectToPage(); }
    private async Task<bool> IsLastAdmin(AppUser u) =>
        await um.IsInRoleAsync(u, Roles.Admin) && (await um.GetUsersInRoleAsync(Roles.Admin)).Count <= 1;

    public async Task<IActionResult> OnPostCreateAsync(string? email, string? password, string? role)
    {
        email = (email ?? "").Trim().ToLowerInvariant();
        if (!ClientHash.IsValid(password)) return Fail("Пароль не был защищён в браузере. Включите JavaScript и обновите страницу.");
        if (email.Length < 3 || !email.Contains('@')) return Fail("Укажите корректный email.");
        if (role == null || !Roles.All.Contains(role)) return Fail("Выберите роль.");
        var u = new AppUser { UserName = email, Email = email, EmailConfirmed = true };
        var res = await um.CreateAsync(u, password ?? "");   // пароль хешируется внутри CreateAsync
        if (!res.Succeeded) return Fail(string.Join(" ", res.Errors.Select(e => e.Description)));
        await um.AddToRoleAsync(u, role);
        return Done($"Пользователь {email} создан.");
    }

    public async Task<IActionResult> OnPostRoleAsync(string id, string? role)
    {
        var u = await um.FindByIdAsync(id);
        if (u == null) return Fail("Пользователь не найден.");
        if (role == null || !Roles.All.Contains(role)) return Fail("Выберите роль.");
        if (role != Roles.Admin && await IsLastAdmin(u)) return Fail("Нельзя снять роль у последнего администратора.");
        await um.RemoveFromRolesAsync(u, await um.GetRolesAsync(u));
        await um.AddToRoleAsync(u, role);
        await um.UpdateSecurityStampAsync(u);   // права обновятся в течение минуты
        return Done("Роль изменена.");
    }

    public async Task<IActionResult> OnPostPasswordAsync(string id, string? password)
    {
        var u = await um.FindByIdAsync(id);
        if (u == null) return Fail("Пользователь не найден.");
        if (!ClientHash.IsValid(password)) return Fail("Пароль не был защищён в браузере. Включите JavaScript и обновите страницу.");
        var token = await um.GeneratePasswordResetTokenAsync(u);
        var res = await um.ResetPasswordAsync(u, token, password ?? "");
        if (!res.Succeeded) return Fail(string.Join(" ", res.Errors.Select(e => e.Description)));
        return Done("Пароль изменён.");
    }

    public async Task<IActionResult> OnPostBlockAsync(string id, bool block)
    {
        var u = await um.FindByIdAsync(id);
        if (u == null) return Fail("Пользователь не найден.");
        if (block)
        {
            if (u.Id == um.GetUserId(User)) return Fail("Нельзя заблокировать самого себя.");
            if (await IsLastAdmin(u)) return Fail("Нельзя заблокировать последнего администратора.");
            await um.SetLockoutEnabledAsync(u, true);
            await um.SetLockoutEndDateAsync(u, DateTimeOffset.MaxValue);
            await um.UpdateSecurityStampAsync(u);   // действующие сессии завершатся
            return Done("Пользователь заблокирован.");
        }
        await um.SetLockoutEndDateAsync(u, null);
        await um.ResetAccessFailedCountAsync(u);
        return Done("Пользователь разблокирован.");
    }

    public async Task<IActionResult> OnPostDeleteAsync(string id)
    {
        var u = await um.FindByIdAsync(id);
        if (u == null) return Fail("Пользователь не найден.");
        if (u.Id == um.GetUserId(User)) return Fail("Нельзя удалить самого себя.");
        if (await IsLastAdmin(u)) return Fail("Нельзя удалить последнего администратора.");
        try
        {
            var res = await um.DeleteAsync(u);
            if (!res.Succeeded) return Fail(string.Join(" ", res.Errors.Select(e => e.Description)));
        }
        catch (Exception)
        {
            return Fail("Нельзя удалить: у пользователя есть статьи или файлы. Заблокируйте учётную запись.");
        }
        return Done("Пользователь удалён.");
    }
}
