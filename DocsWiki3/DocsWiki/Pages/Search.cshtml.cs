using DocsWiki.Data;
using DocsWiki.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DocsWiki.Pages;

public class SearchModel(AppDbContext db) : PageModel
{
    private const int PageSize = 20;
    public record Row(int Id, string Title, int ProjectId, string ProjectName, DateTime UpdatedAt);

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public int P { get; set; } = 1;
    public List<Row> Items { get; set; } = new();
    public int Total { get; set; }
    public int Pages { get; set; } = 1;

    public async Task OnGetAsync()
    {
        if (Q != null && Q.Length > 200) Q = Q[..200];
        ViewData["Q"] = Q;
        if (string.IsNullOrWhiteSpace(Q)) return;

        var pat = "%" + Util.EscapeLike(Q.Trim()) + "%";
        var q = db.Articles.AsNoTracking()
            .Where(a => EF.Functions.ILike(a.Title, pat, "\\") || EF.Functions.ILike(a.Content, pat, "\\"));
        Total = await q.CountAsync();
        Pages = Math.Max(1, (int)Math.Ceiling(Total / (double)PageSize));
        P = Math.Clamp(P, 1, Pages);
        Items = await q.OrderByDescending(a => a.UpdatedAt).ThenByDescending(a => a.Id)
            .Skip((P - 1) * PageSize).Take(PageSize)
            .Select(a => new Row(a.Id, a.Title, a.ProjectId, a.Project.Name, a.UpdatedAt))
            .ToListAsync();
    }
}
