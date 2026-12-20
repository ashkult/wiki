using DocsWiki.Data;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;

namespace DocsWiki.Services;

public class AttachmentService(AppDbContext db, FileStorage storage)
{
    public const long MaxBytes = 20L * 1024 * 1024;

    // SVG и HTML намеренно запрещены: в них может быть исполняемый код (XSS)
    public static readonly HashSet<string> ImageExt = new(StringComparer.OrdinalIgnoreCase)
        { ".png", ".jpg", ".jpeg", ".gif", ".webp" };

    private static readonly HashSet<string> OtherExt = new(StringComparer.OrdinalIgnoreCase)
        { ".pdf", ".txt", ".md", ".csv", ".json", ".xml", ".rtf", ".zip", ".7z",
          ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".odt", ".ods", ".odp" };

    private static readonly FileExtensionContentTypeProvider Types = new();

    public static bool IsAllowed(string ext) => ImageExt.Contains(ext) || OtherExt.Contains(ext);
    public static bool IsImage(string fileName) => ImageExt.Contains(Path.GetExtension(fileName));

    /// <summary>Оставляет только имя файла (без пути и управляющих символов), не длиннее 255 символов.</summary>
    public static string CleanName(string? raw)
    {
        var n = (raw ?? "").Replace('\\', '/');
        n = n[(n.LastIndexOf('/') + 1)..];
        n = new string(n.Where(c => !char.IsControl(c)).ToArray()).Trim();
        if (n.Length == 0) n = "file";
        if (n.Length > 255)
        {
            var ext = Path.GetExtension(n);
            if (ext.Length > 20) ext = "";
            n = n[..(255 - ext.Length)] + ext;
        }
        return n;
    }

    /// <summary>Проверка «магических» байтов: файл с расширением .png должен действительно быть PNG.</summary>
    public static bool LooksLikeImage(string ext, byte[] h)
    {
        bool Starts(params byte[] sig) => h.Length >= sig.Length && h.Take(sig.Length).SequenceEqual(sig);
        switch (ext.ToLowerInvariant())
        {
            case ".png": return Starts(0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A);
            case ".jpg":
            case ".jpeg": return Starts(0xFF, 0xD8, 0xFF);
            case ".gif": return Starts((byte)'G', (byte)'I', (byte)'F', (byte)'8');
            case ".webp": return h.Length >= 12 && Starts((byte)'R', (byte)'I', (byte)'F', (byte)'F')
                                 && h[8] == 'W' && h[9] == 'E' && h[10] == 'B' && h[11] == 'P';
            default: return false;
        }
    }

    public async Task<(Attachment? Att, string? Error)> SaveAsync(int projectId, IFormFile? file, string uploaderId)
    {
        if (file == null || file.Length == 0) return (null, "Выберите непустой файл.");
        if (file.Length > MaxBytes) return (null, "Файл больше 20 МБ.");
        if (!await db.Projects.AnyAsync(p => p.Id == projectId)) return (null, "Проект не найден.");

        var name = CleanName(file.FileName);
        var ext = Path.GetExtension(name);
        if (!IsAllowed(ext)) return (null, "Этот тип файла не разрешён. Допустимы изображения (png, jpg, gif, webp), PDF, документы Office, текст и архивы.");

        var stored = Guid.NewGuid().ToString("N");
        try
        {
            await using (var fs = new FileStream(storage.PathFor(stored), FileMode.CreateNew, FileAccess.Write, FileShare.None))
                await file.CopyToAsync(fs);

            if (ImageExt.Contains(ext))
            {
                var head = new byte[12];
                await using var rs = File.OpenRead(storage.PathFor(stored));
                var n = await rs.ReadAsync(head.AsMemory(0, 12));
                if (!LooksLikeImage(ext, head[..n])) { storage.Delete(stored); return (null, "Содержимое файла не соответствует его расширению."); }
            }

            // тип определяем сами по расширению, а не доверяем заголовку от клиента
            if (!Types.TryGetContentType(name, out var ct)) ct = "application/octet-stream";
            var att = new Attachment
            {
                ProjectId = projectId, FileName = name, StoredName = stored, ContentType = ct,
                Size = file.Length, UploaderId = uploaderId, UploadedAt = DateTime.UtcNow
            };
            db.Attachments.Add(att);
            await db.SaveChangesAsync();
            return (att, null);
        }
        catch (Exception)
        {
            storage.Delete(stored);
            return (null, "Не удалось сохранить файл. Повторите попытку.");
        }
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var a = await db.Attachments.FirstOrDefaultAsync(x => x.Id == id);
        if (a == null) return false;
        db.Attachments.Remove(a);
        await db.SaveChangesAsync();
        storage.Delete(a.StoredName);
        return true;
    }
}
