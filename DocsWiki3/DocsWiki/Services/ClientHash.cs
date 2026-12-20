using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace DocsWiki.Services;

/// <summary>
/// Пароль никогда не уходит на сервер открытым текстом: браузер сам считает
/// PBKDF2-HMAC-SHA256(пароль, соль = "docswiki:" + email, 100 000 итераций) и отправляет hex-строку.
/// Сервер получает эту строку и хранит её уже вторым, серверным хешем (Identity, PBKDF2-HMAC-SHA512 + соль).
/// Здесь — та же функция на стороне сервера (для начального заполнения), она обязана совпадать с wwwroot/js/pwhash.js.
/// </summary>
public static partial class ClientHash
{
    public const int Iterations = 100_000;

    public static string Compute(string email, string password)
    {
        var salt = Encoding.UTF8.GetBytes("docswiki:" + email.Trim().ToLowerInvariant());
        var bytes = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), salt, Iterations, HashAlgorithmName.SHA256, 32);
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    [GeneratedRegex("^[0-9a-f]{64}$")]
    private static partial Regex HexRegex();

    public static bool IsValid(string? s) => s != null && HexRegex().IsMatch(s);
}
