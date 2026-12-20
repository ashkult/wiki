using System.Security.Claims;
using DocsWiki.Data;

namespace DocsWiki.Services;

public static class UserExtensions
{
    /// <summary>Редактор и администратор могут менять содержимое; читатель — только читать.</summary>
    public static bool CanEdit(this ClaimsPrincipal u) => u.IsInRole(Roles.Editor) || u.IsInRole(Roles.Admin);
}

/// <summary>Элемент «хлебных крошек»; Url = null у текущей страницы.</summary>
public record Crumb(string Text, string? Url);
