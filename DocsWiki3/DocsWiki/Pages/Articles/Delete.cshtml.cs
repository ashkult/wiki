using DocsWiki.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DocsWiki.Pages.Articles;

[Authorize(Roles = Roles.EditorOrAdmin)]
public class DeleteModel(AppDbContext db) : PageModel
{
    [BindProperty(SupportsGet = true)] public int Id { get; set; }
    public string Title { get; set; } = "";

    public async Task<IActionResult> OnGetAsync()
    {
        var t = await db.Articles.AsNoTracking().Where(a => a.Id == Id).Select(a => a.Title).FirstOrDefaultAsync();
        if (t == null) return NotFound();
        Title = t;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var pid = await db.Articles.Where(a => a.Id == Id).Select(a => (int?)a.ProjectId).FirstOrDefaultAsync();
        if (pid == null) return NotFound();
        await db.Articles.Where(a => a.Id == Id).ExecuteDeleteAsync();
        return Redirect("/Projects/Details/" + pid);
    }
}
