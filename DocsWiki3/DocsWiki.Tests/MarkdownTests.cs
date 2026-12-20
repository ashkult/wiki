using DocsWiki.Services;
using Xunit;

public class MarkdownTests
{
    private readonly MarkdownService _md = new();

    [Fact] public void ScriptTag_IsNotRendered() =>
        Assert.DoesNotContain("<script", _md.ToSafeHtml("<script>alert(1)</script>"), StringComparison.OrdinalIgnoreCase);

    [Fact] public void JavascriptLink_IsRemoved() =>
        Assert.DoesNotContain("javascript:", _md.ToSafeHtml("[x](javascript:alert(1))"), StringComparison.OrdinalIgnoreCase);

    [Fact] public void EventHandlerAttribute_IsRemoved() =>
        Assert.DoesNotContain("onerror", _md.ToSafeHtml("<img src=x onerror=alert(1)>"), StringComparison.OrdinalIgnoreCase);

    [Fact] public void Table_IsRendered() =>
        Assert.Contains("<table", _md.ToSafeHtml("|a|b|\n|-|-|\n|1|2|"));

    [Fact] public void InternalLink_IsKept() =>
        Assert.Contains("href=\"/articles/5\"", _md.ToSafeHtml("[a](/articles/5)"));

    [Fact] public void CodeBlock_IsRendered() =>
        Assert.Contains("<pre><code", _md.ToSafeHtml("```\nx\n```"));

    [Fact] public void Normalize_IsCaseInsensitiveAndTrimmed() =>
        Assert.Equal(Util.Norm("Привет "), Util.Norm(" ПРИВЕТ"));

    [Fact] public void Headings_GetTocAndSafeIds()
    {
        var r = _md.Render("# Первый\n\n## Второй\n");
        Assert.Equal(2, r.Toc.Count);
        Assert.Equal("sec-1", r.Toc[0].Id);
        Assert.Contains("id=\"sec-2\"", r.Html);
    }

    [Fact] public void ImageFromUploads_IsKept() =>
        Assert.Contains("src=\"/files/7\"", _md.ToSafeHtml("![рис](/files/7)"));

    [Theory]
    [InlineData(".png", true)] [InlineData(".PDF", true)] [InlineData(".docx", true)]
    [InlineData(".svg", false)] [InlineData(".html", false)] [InlineData(".exe", false)] [InlineData("", false)]
    public void FileExtensions_AreChecked(string ext, bool allowed) =>
        Assert.Equal(allowed, AttachmentService.IsAllowed(ext));

    [Fact] public void FakePng_IsRejected() =>
        Assert.False(AttachmentService.LooksLikeImage(".png", new byte[] { 0x3C, 0x68, 0x74, 0x6D, 0x6C }));

    [Fact] public void RealPng_IsAccepted() =>
        Assert.True(AttachmentService.LooksLikeImage(".png", new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0 }));

    [Fact] public void FileName_PathIsStripped() =>
        Assert.Equal("a.png", AttachmentService.CleanName("..\\..\\etc/x/a.png"));
}
