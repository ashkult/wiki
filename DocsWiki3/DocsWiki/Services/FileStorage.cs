namespace DocsWiki.Services;

/// <summary>Папка на диске для загруженных файлов (Storage:Path, по умолчанию App_Data/uploads).</summary>
public class FileStorage
{
    public string Root { get; }

    public FileStorage(IConfiguration cfg, IWebHostEnvironment env)
    {
        var p = cfg["Storage:Path"];
        Root = string.IsNullOrWhiteSpace(p) ? Path.Combine(env.ContentRootPath, "App_Data", "uploads") : p;
        Directory.CreateDirectory(Root);
    }

    /// <summary>storedName — всегда GUID без разделителей, выйти за пределы папки нельзя.</summary>
    public string PathFor(string storedName) => Path.Combine(Root, storedName);

    public void Delete(string storedName)
    {
        try { File.Delete(PathFor(storedName)); } catch (IOException) { }
    }
}
