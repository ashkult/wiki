using DocsWiki.Data;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DocsWiki.Pages;

public class IndexModel(AppDbContext db) : PageModel
{
    public record ProjectRow(int Id, string Name, string? Description, int Count);
    public List<ProjectRow> Projects { get; set; } = new();

    public async Task OnGetAsync() =>
        Projects = await db.Projects.AsNoTracking().OrderBy(p => EF.Functions.Collate(p.Name, "natural_ru")).ThenBy(p => p.Id)
            .Select(p => new ProjectRow(p.Id, p.Name, p.Description, p.Articles.Count))
            .ToListAsync();
}
