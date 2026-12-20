using Microsoft.AspNetCore.Identity;

namespace DocsWiki.Data;

public static class Roles
{
    public const string Reader = "Reader";
    public const string Editor = "Editor";
    public const string Admin = "Admin";
    /// <summary>Для [Authorize(Roles = ...)]: запятая означает «любая из ролей».</summary>
    public const string EditorOrAdmin = Editor + "," + Admin;
    public static readonly string[] All = { Reader, Editor, Admin };
}

public class AppUser : IdentityUser { }

public class Project
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    /// <summary>Нормализованное имя для уникального индекса без учёта регистра.</summary>
    public string NameNormalized { get; set; } = "";
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<Article> Articles { get; set; } = new();
    public List<Attachment> Attachments { get; set; } = new();
}

public class Article
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;
    public string Title { get; set; } = "";
    public string TitleNormalized { get; set; } = "";
    public string Content { get; set; } = "";
    public string AuthorId { get; set; } = "";
    public AppUser Author { get; set; } = null!;
    public string LastEditorId { get; set; } = "";
    public AppUser LastEditor { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int Version { get; set; } = 1;
}

/// <summary>Загруженный файл проекта. Содержимое лежит на диске под случайным именем, в БД — только метаданные.</summary>
public class Attachment
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;
    /// <summary>Исходное имя файла (только для показа и скачивания).</summary>
    public string FileName { get; set; } = "";
    /// <summary>Случайное имя на диске (GUID без расширения): по нему нельзя угадать путь или запустить файл.</summary>
    public string StoredName { get; set; } = "";
    public string ContentType { get; set; } = "application/octet-stream";
    public long Size { get; set; }
    public string UploaderId { get; set; } = "";
    public AppUser Uploader { get; set; } = null!;
    public DateTime UploadedAt { get; set; }
}
