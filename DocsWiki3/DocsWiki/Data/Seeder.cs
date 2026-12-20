using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using DocsWiki.Services;

namespace DocsWiki.Data;

public static class Seeder
{
    public static async Task RunAsync(IServiceProvider sp)
    {
        var db = sp.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();

        var cfg = sp.GetRequiredService<IConfiguration>();
        var log = sp.GetRequiredService<ILoggerFactory>().CreateLogger("Seeder");
        var rm = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var um = sp.GetRequiredService<UserManager<AppUser>>();

        foreach (var r in Roles.All)
            if (!await rm.RoleExistsAsync(r)) await rm.CreateAsync(new IdentityRole(r));

        var admin = await EnsureUser(um, log, cfg["Seed:AdminEmail"] ?? "admin@docswiki.local", cfg["Seed:AdminPassword"], Roles.Admin);
        var editor = await EnsureUser(um, log, cfg["Seed:EditorEmail"] ?? "editor@docswiki.local", cfg["Seed:EditorPassword"], Roles.Editor);
        await EnsureUser(um, log, cfg["Seed:ReaderEmail"] ?? "reader@docswiki.local", cfg["Seed:ReaderPassword"], Roles.Reader);

        var author = editor ?? admin;
        if (author != null && !await db.Projects.AnyAsync()) await SeedDemo(db, author.Id);
    }

    private static async Task<AppUser?> EnsureUser(UserManager<AppUser> um, ILogger log, string email, string? password, string role)
    {
        var u = await um.FindByNameAsync(email);
        if (u != null) return u;
        if (string.IsNullOrWhiteSpace(password))
        {
            log.LogWarning("Пароль для {Email} не задан (Seed:*Password), пользователь не создан.", email);
            return null;
        }
        u = new AppUser { UserName = email, Email = email, EmailConfirmed = true };
        var res = await um.CreateAsync(u, ClientHash.Compute(email, password));   // как если бы пароль захешировал браузер
        if (!res.Succeeded)
        {
            log.LogError("Не удалось создать {Email}: {Errors}", email, string.Join("; ", res.Errors.Select(e => e.Description)));
            return null;
        }
        await um.AddToRoleAsync(u, role);
        return u;
    }

    private static async Task SeedDemo(AppDbContext db, string userId)
    {
        var now = DateTime.UtcNow;
        var p = new Project { Name = "Демонстрационный проект", NameNormalized = Util.Norm("Демонстрационный проект"),
            Description = "Примеры всех обязательных элементов Markdown.", CreatedAt = now, UpdatedAt = now };
        var empty = new Project { Name = "Пустой проект", NameNormalized = Util.Norm("Пустой проект"),
            Description = "Проект без статей для проверки пустого состояния.", CreatedAt = now, UpdatedAt = now };
        db.Projects.AddRange(p, empty);
        await db.SaveChangesAsync();

        Article Make(string title, string content) => new()
        {
            ProjectId = p.Id, Title = title, TitleNormalized = Util.Norm(title), Content = content,
            AuthorId = userId, LastEditorId = userId, CreatedAt = now, UpdatedAt = now, Version = 1
        };

        var guide = Make("Руководство по Markdown", """
# Заголовок первого уровня

## Заголовок второго уровня

Обычный абзац с **жирным**, *курсивом* и [внешней ссылкой](https://example.com).

Второй абзац текста.

- Маркированный список
- Второй пункт
  - Вложенный пункт

1. Нумерованный список
2. Второй пункт

> Это цитата.

| Колонка A | Колонка B |
|-----------|-----------|
| 1         | 2         |
| 3         | 4         |

Строка кода `var x = 1;` внутри текста и блок:

```csharp
Console.WriteLine("Привет, мир!");
```
""");
        db.Articles.Add(guide);
        await db.SaveChangesAsync();

        db.Articles.Add(Make("Ссылки между статьями",
            "# Ссылки между статьями\n\nПостоянный адрес статьи содержит её ID, поэтому ссылка не ломается при переименовании.\n\n" +
            $"Перейти к статье: [Руководство по Markdown](/articles/{guide.Id})."));

        db.Articles.Add(Make("Безопасность вставок", """
# Проверка защиты

Сырой HTML не выполняется: <script>alert('xss')</script>

Опасная ссылка: [нажми](javascript:alert(1))

<img src=x onerror=alert(1)>
"""));
        await db.SaveChangesAsync();
    }
}
