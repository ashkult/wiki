using DocsWiki.Data;
using DocsWiki.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DocsWiki.Pages.Projects;

[Authorize(Roles = Roles.EditorOrAdmin)]
public class DeleteModel(AppDbContext db, FileStorage storage) : PageModel
{
    [BindProperty(SupportsGet = true)] public int Id { get; set; }
    public string Name { get; set; } = "";
    public int Count { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var p = await db.Projects.AsNoTracking().Where(x => x.Id == Id)
            .Select(x => new { x.Name, C = x.Articles.Count }).FirstOrDefaultAsync();
        if (p == null) return NotFound();
        Name = p.Name; Count = p.C;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        // статьи и проект удаляются одной транзакцией
        await using var tx = await db.Database.BeginTransactionAsync();
        var stored = await db.Attachments.Where(a => a.ProjectId == Id).Select(a => a.StoredName).ToListAsync();
        await db.Articles.Where(a => a.ProjectId == Id).ExecuteDeleteAsync();
        await db.Attachments.Where(a => a.ProjectId == Id).ExecuteDeleteAsync();
        var n = await db.Projects.Where(p => p.Id == Id).ExecuteDeleteAsync();
        await tx.CommitAsync();
        foreach (var f in stored) storage.Delete(f);   // файлы с диска — только после успешного удаления из БД
        return n == 0 ? NotFound() : Redirect("/");
    }
}
