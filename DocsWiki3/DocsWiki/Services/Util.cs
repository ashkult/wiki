using Npgsql;

namespace DocsWiki.Services;

public static class Util
{
    public static string Norm(string s) => s.Trim().ToUpperInvariant();

    public static string Fmt(DateTime d) => d.ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss");

    public static string EscapeLike(string s) =>
        s.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    /// <summary>Нарушение уникального ограничения PostgreSQL (SQLSTATE 23505).</summary>
    public static bool IsUnique(Exception? e)
    {
        while (e != null)
        {
            if (e is PostgresException p && p.SqlState == PostgresErrorCodes.UniqueViolation) return true;
            e = e.InnerException;
        }
        return false;
    }

    public static string SafeFileName(string title)
    {
        var bad = Path.GetInvalidFileNameChars();
        var clean = new string(title.Select(c => bad.Contains(c) ? '_' : c).ToArray()).Trim();
        return string.IsNullOrEmpty(clean) ? "article" : clean;
    }

    public static string Size(long bytes) => bytes switch
    {
        < 1024 => bytes + " Б",
        < 1024 * 1024 => (bytes / 1024.0).ToString("0.#") + " КБ",
        _ => (bytes / 1024.0 / 1024.0).ToString("0.#") + " МБ"
    };

    public static string RoleName(string role) => role switch
    {
        "Admin" => "администратор",
        "Editor" => "редактор",
        _ => "читатель"
    };
}
