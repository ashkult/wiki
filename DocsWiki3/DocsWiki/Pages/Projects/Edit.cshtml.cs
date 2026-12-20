using DocsWiki.Data;
using DocsWiki.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DocsWiki.Pages.Projects;

[Authorize(Roles = Roles.EditorOrAdmin)]
public class EditModel(AppDbContext db) : PageModel
{
    [BindProperty(SupportsGet = true)] public int? Id { get; set; }
    [BindProperty] public string? Name { get; set; }
    [BindProperty] public string? Description { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        if (Id != null)
        {
            var p = await db.Projects.AsNoTracking().FirstOrDefaultAsync(x => x.Id == Id);
            if (p == null) return NotFound();
            Name = p.Name; Description = p.Description;
        }
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        ModelState.Clear();
        var name = (Name ?? "").Trim();
        var desc = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim();
        if (name.Length < 1 || name.Length > 200) ModelState.AddModelError("Name", "Название обязательно: от 1 до 200 символов.");
        if (desc != null && desc.Length > 2000) ModelState.AddModelError("Description", "Описание не должно превышать 2000 символов.");
        if (!ModelState.IsValid) return Page();

        try
        {
            var now = DateTime.UtcNow;
            Project? p;
            if (Id == null) { p = new Project { CreatedAt = now }; db.Projects.Add(p); }
            else
            {
                p = await db.Projects.FirstOrDefaultAsync(x => x.Id == Id);
                if (p == null) return NotFound();
            }
            p.Name = name; p.NameNormalized = Util.Norm(name); p.Description = desc; p.UpdatedAt = now;
            await db.SaveChangesAsync();
            return RedirectToPage("Details", new { id = p.Id });
        }
        catch (Exception ex) when (Util.IsUnique(ex))
        {
            ModelState.AddModelError("Name", "Проект с таким названием уже существует.");
        }
        catch (Exception)
        {
            ModelState.AddModelError("", "Не удалось сохранить проект. Повторите попытку.");
        }
        return Page();
    }
}
