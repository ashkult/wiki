using DocsWiki.Data;
using DocsWiki.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DocsWiki.Pages.Projects;

public class DetailsModel(AppDbContext db, AttachmentService attachments, UserManager<AppUser> users) : PageModel
{
    private const int PageSize = 20;
    public record ArticleRow(int Id, string Title, DateTime UpdatedAt);
    public record FileRow(int Id, string FileName, long Size, DateTime UploadedAt, string? Uploader);

    [BindProperty(SupportsGet = true)] public int Id { get; set; }
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public string Sort { get; set; } = "date";
    [BindProperty(SupportsGet = true)] public string Dir { get; set; } = "desc";
    [BindProperty(SupportsGet = true)] public int P { get; set; } = 1;

    public Project? Project { get; set; }
    public List<ArticleRow> Items { get; set; } = new();
    public int Total { get; set; }
    public int ArticleCount { get; set; }
    public int Pages { get; set; } = 1;
    public List<FileRow> Files { get; set; } = new();
    public string? UploadError { get; set; }

    public async Task<IActionResult> OnGetAsync() => await LoadAsync() ? Page() : NotFound();

    public async Task<IActionResult> OnPostUploadAsync(IFormFile? file)
    {
        if (!User.CanEdit()) return Forbid();
        var (att, error) = await attachments.SaveAsync(Id, file, users.GetUserId(User)!);
        if (att == null) { UploadError = error; return await LoadAsync() ? Page() : NotFound(); }
        return RedirectToPage("Details", new { id = Id });
    }

    public async Task<IActionResult> OnPostDeleteFileAsync(int fileId)
    {
        if (!User.CanEdit()) return Forbid();
        // удалять можно только файл этого проекта
        var ok = await db.Attachments.AnyAsync(a => a.Id == fileId && a.ProjectId == Id);
        if (ok) await attachments.DeleteAsync(fileId);
        return RedirectToPage("Details", new { id = Id });
    }

    private async Task<bool> LoadAsync()
    {
        Project = await db.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == Id);
        if (Project == null) return false;

        Sort = Sort == "title" ? "title" : "date";
        Dir = Dir == "asc" ? "asc" : "desc";

        var all = db.Articles.AsNoTracking().Where(a => a.ProjectId == Id);
        var q = all;
        if (string.IsNullOrWhiteSpace(Q))
        {
            Total = ArticleCount = await all.CountAsync();
        }
        else
        {
            var pat = "%" + Util.EscapeLike(Q.Trim()) + "%";
            q = all.Where(a => EF.Functions.ILike(a.Title, pat, "\\") || EF.Functions.ILike(a.Content, pat, "\\"));
            Total = await q.CountAsync();
            ArticleCount = Total > 0 ? Total : await all.CountAsync();   // нужно только для «в проекте нет статей»
        }

        Pages = Math.Max(1, (int)Math.Ceiling(Total / (double)PageSize));
        P = Math.Clamp(P, 1, Pages);

        var asc = Dir == "asc";
        // Заголовки — натуральный порядок (2 < 10); при равенстве всегда добавляется Id в том же направлении,
        // поэтому порядок устойчив и страницы не «перемешиваются» (в т.ч. при одинаковом времени изменения).
        IOrderedQueryable<Article> ordered = Sort == "title"
            ? (asc ? q.OrderBy(a => EF.Functions.Collate(a.Title, "natural_ru"))
                   : q.OrderByDescending(a => EF.Functions.Collate(a.Title, "natural_ru")))
            : (asc ? q.OrderBy(a => a.UpdatedAt) : q.OrderByDescending(a => a.UpdatedAt));
        ordered = asc ? ordered.ThenBy(a => a.Id) : ordered.ThenByDescending(a => a.Id);

        Items = await ordered
            .Skip((P - 1) * PageSize).Take(PageSize)
            .Select(a => new ArticleRow(a.Id, a.Title, a.UpdatedAt))   // Content не загружаем
            .ToListAsync();

        Files = await db.Attachments.AsNoTracking().Where(a => a.ProjectId == Id)
            .OrderByDescending(a => a.UploadedAt).ThenByDescending(a => a.Id).Take(200)
            .Select(a => new FileRow(a.Id, a.FileName, a.Size, a.UploadedAt, a.Uploader.UserName))
            .ToListAsync();
        return true;
    }
}
