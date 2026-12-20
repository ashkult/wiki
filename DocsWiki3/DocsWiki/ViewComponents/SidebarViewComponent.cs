using DocsWiki.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DocsWiki.ViewComponents;

/// <summary>Левое дерево навигации (как в wiki.js): проекты, а у текущего проекта — список его статей.</summary>
public class SidebarViewComponent(AppDbContext db) : ViewComponent
{
    private const int MaxArticles = 100;
    public record ProjectItem(int Id, string Name, int Count);
    public record ArticleItem(int Id, string Title);
    public record Vm(List<ProjectItem> Projects, int? ProjectId, int? ArticleId, List<ArticleItem> Articles, bool More);

    public async Task<IViewComponentResult> InvokeAsync(int? projectId, int? articleId)
    {
        try
        {
            var projects = await db.Projects.AsNoTracking()
                .OrderBy(p => EF.Functions.Collate(p.Name, "natural_ru")).ThenBy(p => p.Id)
                .Select(p => new ProjectItem(p.Id, p.Name, p.Articles.Count)).ToListAsync();

            var arts = new List<ArticleItem>();
            if (projectId != null && projects.Any(p => p.Id == projectId))
                arts = await db.Articles.AsNoTracking().Where(a => a.ProjectId == projectId)
                    .OrderBy(a => EF.Functions.Collate(a.Title, "natural_ru")).ThenBy(a => a.Id)
                    .Take(MaxArticles + 1).Select(a => new ArticleItem(a.Id, a.Title)).ToListAsync();

            var more = arts.Count > MaxArticles;
            if (more) arts.RemoveAt(arts.Count - 1);
            return View(new Vm(projects, projectId, articleId, arts, more));
        }
        catch (Exception)
        {
            // навигация не должна ронять страницу (в том числе страницу ошибки)
            return View(new Vm(new(), null, null, new(), false));
        }
    }
}
