using DocsWiki.Data;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DocsWiki.Services;

public static class FileEndpoints
{
    public static void MapFileEndpoints(this WebApplication app)
    {
        // Загрузка из редактора статьи (fetch + токен в заголовке). Только редактор и администратор.
        app.MapPost("/api/files", async (HttpContext ctx, IAntiforgery af, AttachmentService files,
            UserManager<AppUser> users, int projectId) =>
        {
            try { await af.ValidateRequestAsync(ctx); }
            catch (AntiforgeryValidationException) { return Results.BadRequest(new { error = "Недействительный токен безопасности. Обновите страницу." }); }
            if (!ctx.Request.HasFormContentType) return Results.BadRequest(new { error = "Ожидается загрузка файла." });

            var form = await ctx.Request.ReadFormAsync();
            var (att, error) = await files.SaveAsync(projectId, form.Files.FirstOrDefault(), users.GetUserId(ctx.User)!);
            if (att == null) return Results.BadRequest(new { error });
            return Results.Json(new { id = att.Id, name = att.FileName, url = "/files/" + att.Id, isImage = AttachmentService.IsImage(att.FileName) });
        }).RequireAuthorization(new AuthorizeAttribute { Roles = Roles.EditorOrAdmin });

        // Скачивание/показ: любой вошедший пользователь. Изображения — прямо на странице, остальное — как вложение.
        app.MapGet("/files/{id:int}", async (int id, AppDbContext db, FileStorage storage) =>
        {
            var a = await db.Attachments.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            if (a == null) return Results.NotFound();
            var path = storage.PathFor(a.StoredName);
            if (!File.Exists(path)) return Results.NotFound();
            var stream = File.OpenRead(path);
            return AttachmentService.IsImage(a.FileName)
                ? Results.File(stream, a.ContentType)
                : Results.File(stream, a.ContentType, a.FileName);
        }).RequireAuthorization();
    }
}
