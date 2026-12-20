using DocsWiki.Data;
using DocsWiki.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddIdentity<AppUser, IdentityRole>(o =>
{
    // Сервер получает не пароль, а 64-символьный хеш из браузера (см. ClientHash), поэтому правила состава пароля
    // (цифра, заглавная буква, символ) проверяются в браузере до хеширования, а здесь — только длина строки.
    o.Password.RequiredLength = 8;
    o.Password.RequireDigit = false;
    o.Password.RequireLowercase = false;
    o.Password.RequireUppercase = false;
    o.Password.RequireNonAlphanumeric = false;
    o.Lockout.MaxFailedAccessAttempts = 5;
    o.User.RequireUniqueEmail = true;
}).AddEntityFrameworkStores<AppDbContext>().AddDefaultTokenProviders();

// Пароли в БД — только соль + необратимый хеш PBKDF2 (HMAC-SHA512). 210 000 итераций делают подбор по украденной БД дорогим;
// старые хеши автоматически перехешируются при следующем входе пользователя.
builder.Services.Configure<PasswordHasherOptions>(o => o.IterationCount = 210_000);
// Смена роли или блокировка применяются в течение минуты (сессия перепроверяется)
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(1));

// Лимиты загрузки файлов
builder.Services.Configure<FormOptions>(o => o.MultipartBodyLengthLimit = AttachmentService.MaxBytes + 1024 * 1024);
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = AttachmentService.MaxBytes + 5 * 1024 * 1024);

builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Account/Login";
    o.Cookie.HttpOnly = true;
    o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;   // по HTTPS кука помечается Secure
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.ExpireTimeSpan = TimeSpan.FromHours(8);
    // Недостаточно прав -> честный 403, а не редирект
    o.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = 403; return Task.CompletedTask; };
});

builder.Services.AddSingleton<MarkdownService>();
builder.Services.AddSingleton<FileStorage>();
builder.Services.AddScoped<AttachmentService>();
builder.Services.AddAntiforgery(o => o.HeaderName = "RequestVerificationToken");
builder.Services.AddRazorPages(o =>
{
    o.Conventions.AuthorizeFolder("/");
    o.Conventions.AllowAnonymousToPage("/Account/Login");
    o.Conventions.AllowAnonymousToPage("/Error");
});

var app = builder.Build();

app.UseExceptionHandler("/Error");   // без трассировок и внутренних ошибок БД
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseStatusCodePagesWithReExecute("/Error", "?code={0}");
app.UseHttpsRedirection();   // если настроен HTTPS-порт, пароль не уходит открытым текстом по HTTP
app.Use(async (ctx, next) =>
{
    var h = ctx.Response.Headers;
    h["X-Content-Type-Options"] = "nosniff";
    h["X-Frame-Options"] = "DENY";
    h["Referrer-Policy"] = "same-origin";
    h["Content-Security-Policy"] = "default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data: https:; " +
                                   "object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";
    await next();
});
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

using (var scope = app.Services.CreateScope())
    await Seeder.RunAsync(scope.ServiceProvider);

// Предпросмотр: тот же серверный рендер, что и при чтении статьи
app.MapPost("/api/preview", async (HttpContext ctx, IAntiforgery af, MarkdownService md, PreviewRequest req) =>
{
    try { await af.ValidateRequestAsync(ctx); }
    catch (AntiforgeryValidationException) { return Results.BadRequest(); }
    if ((req.Text?.Length ?? 0) > 200_000) return Results.BadRequest();
    return Results.Text(md.ToSafeHtml(req.Text), "text/html; charset=utf-8");
}).RequireAuthorization();

app.MapFileEndpoints();
app.MapRazorPages();
app.Run();

public record PreviewRequest(string? Text);
