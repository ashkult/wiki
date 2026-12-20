using DocsWiki.Data;
using DocsWiki.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DocsWiki.Pages.Articles;

[Authorize(Roles = Roles.EditorOrAdmin)]
public class EditModel(AppDbContext db, UserManager<AppUser> users) : PageModel
{
    [BindProperty(SupportsGet = true)] public int? Id { get; set; }
    [BindProperty(SupportsGet = true)] public int ProjectId { get; set; }
    [BindProperty] public string? Title { get; set; }
    [BindProperty] public string? Content { get; set; }
    [BindProperty] public int Version { get; set; }

    public string ProjectName { get; set; } = "";
    public bool Conflict { get; set; }
    public bool Failed { get; set; }

    /// <summary>Определяет проект (для правки — из БД, для создания — по параметру).</summary>
    private async Task<bool> LoadContextAsync()
    {
        if (Id != null)
        {
            var a = await db.Articles.AsNoTracking().Where(x => x.Id == Id)
                .Select(x => new { x.ProjectId, PN = x.Project.Name }).FirstOrDefaultAsync();
            if (a == null) return false;
            ProjectId = a.ProjectId; ProjectName = a.PN;
            return true;
        }
        var name = await db.Projects.AsNoTracking().Where(p => p.Id == ProjectId).Select(p => p.Name).FirstOrDefaultAsync();
        if (name == null) return false;
        ProjectName = name;
        return true;
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (!await LoadContextAsync()) return NotFound();
        if (Id != null)
        {
            var a = await db.Articles.AsNoTracking().FirstAsync(x => x.Id == Id);
            Title = a.Title; Content = a.Content; Version = a.Version;
        }
        return Page();   // при создании в БД ничего не пишется
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!await LoadContextAsync()) return NotFound();
        ModelState.Clear();

        var title = (Title ?? "").Trim();
        var content = (Content ?? "").Replace("\r\n", "\n");
        if (title.Length < 1 || title.Length > 200) ModelState.AddModelError("Title", "Заголовок обязателен: от 1 до 200 символов.");
        if (string.IsNullOrWhiteSpace(content)) ModelState.AddModelError("Content", "Содержимое не может быть пустым или состоять только из пробелов.");
        else if (content.Length > 100_000) ModelState.AddModelError("Content", "Содержимое не должно превышать 100 000 символов.");
        if (!ModelState.IsValid) { Failed = true; return Page(); }

        var uid = users.GetUserId(User)!;
        var now = DateTime.UtcNow;
        try
        {
            if (Id == null)
            {
                var art = new Article
                {
                    ProjectId = ProjectId, Title = title, TitleNormalized = Util.Norm(title), Content = content,
                    AuthorId = uid, LastEditorId = uid, CreatedAt = now, UpdatedAt = now, Version = 1
                };
                db.Articles.Add(art);
                await db.SaveChangesAsync();
                return Redirect("/articles/" + art.Id);
            }

            // Атомарная проверка версии и запись: UPDATE ... WHERE id = @id AND version = @version
            var norm = Util.Norm(title);
            var rows = await db.Articles.Where(x => x.Id == Id && x.Version == Version)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.Title, title)
                    .SetProperty(x => x.TitleNormalized, norm)
                    .SetProperty(x => x.Content, content)
                    .SetProperty(x => x.LastEditorId, uid)
                    .SetProperty(x => x.UpdatedAt, now)
                    .SetProperty(x => x.Version, x => x.Version + 1));
            if (rows == 1) return Redirect("/articles/" + Id);

            if (!await db.Articles.AnyAsync(x => x.Id == Id)) return NotFound();
            Conflict = true;
            ModelState.AddModelError("", "Статья уже изменена другим пользователем. Сохранение отклонено. Ваш текст сохранён в редакторе — скопируйте его и обновите данные.");
        }
        catch (Exception ex) when (Util.IsUnique(ex))
        {
            ModelState.AddModelError("Title", "В этом проекте уже есть статья с таким заголовком.");
        }
        catch (Exception)
        {
            ModelState.AddModelError("", "Не удалось сохранить статью. Введённый текст сохранён, повторите попытку.");
        }
        Failed = true;
        return Page();
    }
}
