using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DocsWiki.Pages;

[AllowAnonymous, IgnoreAntiforgeryToken]
public class ErrorModel : PageModel
{
    public int Code { get; set; }
    public string Message { get; set; } = "";
    public void OnGet(int? code) => Setup(code);
    public void OnPost(int? code) => Setup(code);

    private void Setup(int? code)
    {
        Code = code ?? Response.StatusCode;
        if (Code < 400) Code = 500;
        Message = Code switch
        {
            403 => "Недостаточно прав для этого действия.",
            404 => "Страница не найдена.",
            _ => "Произошла ошибка. Повторите попытку позже."
        };
        Response.StatusCode = Code;
    }
}
