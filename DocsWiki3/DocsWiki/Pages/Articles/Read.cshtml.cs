using System.Text;
using DocsWiki.Data;
using DocsWiki.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DocsWiki.Pages.Articles;

public class ReadModel(AppDbContext db, MarkdownService md) : PageModel
{
    public record View(int Id, int ProjectId, string ProjectName, string Title, string Content,
        string? Author, string? LastEditor, DateTime UpdatedAt, int Version);

    public View? Article { get; set; }
    public string Html { get; set; } = "";
    public IReadOnlyList<TocItem> Toc { get; set; } = Array.Empty<TocItem>();

    public async Task<IActionResult> OnGetAsync(int id)
    {
        Article = await db.Articles.AsNoTracking().Where(a => a.Id == id)
            .Select(a => new View(a.Id, a.ProjectId, a.Project.Name, a.Title, a.Content,
                a.Author.UserName, a.LastEditor.UserName, a.UpdatedAt, a.Version))
            .FirstOrDefaultAsync();
        if (Article == null) { Response.StatusCode = 404; return Page(); }   // страница «Статья не найдена»
        var r = md.Render(Article.Content);
        Html = r.Html; Toc = r.Toc;
        return Page();
    }

    public async Task<IActionResult> OnGetDownloadAsync(int id)
    {
        var a = await db.Articles.AsNoTracking().Where(x => x.Id == id)
            .Select(x => new { x.Title, x.Content }).FirstOrDefaultAsync();
        if (a == null) return NotFound();
        var bytes = new UTF8Encoding(false).GetBytes(a.Content);
        return File(bytes, "text/markdown; charset=utf-8", Util.SafeFileName(a.Title) + ".md");
    }
}
