using System.Text;
using Ganss.Xss;
using Markdig;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace DocsWiki.Services;

public record TocItem(int Level, string Id, string Text);
public record RenderResult(string Html, IReadOnlyList<TocItem> Toc);

/// <summary>
/// Единая точка преобразования Markdown -> HTML. Используется и для предпросмотра,
/// и для чтения, поэтому результат совпадает. Сырой HTML отключён, результат очищается.
/// </summary>
public class MarkdownService
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UseAdvancedExtensions()
        .DisableHtml()
        .Build();

    // Санитайзер настраивается один раз на поток и переиспользуется (раньше создавался на каждый запрос)
    private static readonly ThreadLocal<HtmlSanitizer> Sanitizer = new(() =>
    {
        var sanitizer = new HtmlSanitizer();
        sanitizer.AllowedSchemes.Clear();
        foreach (var s in new[] { "http", "https", "mailto" }) sanitizer.AllowedSchemes.Add(s);
        sanitizer.AllowedAttributes.Add("id");   // якоря заголовков (sec-1, sec-2, ...) для содержания статьи
        return sanitizer;
    });

    public string ToSafeHtml(string? markdown) => Render(markdown).Html;

    /// <summary>HTML + содержание. Идентификаторы заголовков задаём сами (sec-N), поэтому пользовательский текст не влияет на id.</summary>
    public RenderResult Render(string? markdown)
    {
        var doc = Markdown.Parse(markdown ?? "", Pipeline);
        var toc = new List<TocItem>();
        var n = 0;
        foreach (var h in doc.Descendants<HeadingBlock>())
        {
            var id = "sec-" + (++n);
            h.GetAttributes().Id = id;
            toc.Add(new TocItem(Math.Clamp(h.Level, 1, 4), id, PlainText(h)));
        }
        var html = Markdown.ToHtml(doc, Pipeline);
        return new RenderResult(Sanitizer.Value!.Sanitize(html), toc);
    }

    private static string PlainText(HeadingBlock h)
    {
        if (h.Inline == null) return "";
        var sb = new StringBuilder();
        foreach (var x in h.Inline.Descendants())
        {
            if (x is LiteralInline li) sb.Append(li.Content.ToString());
            else if (x is CodeInline ci) sb.Append(ci.Content);
        }
        return sb.ToString().Trim();
    }
}
