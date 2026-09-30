using AngleSharp.Html.Parser;
using Content.Application.Interfaces;
using Content.Application.Validators.Articles;
using Ganss.Xss;

namespace Content.Infrastructure.Security;

public sealed class RichTextSanitizer : IRichTextSanitizer
{
    public string Sanitize(string html)
    {
        var sanitizer = new HtmlSanitizer();
        sanitizer.AllowedTags.Clear();
        sanitizer.AllowedTags.UnionWith(new[] { "p", "br", "h1", "h2", "h3", "h4", "h5", "h6", "strong", "b", "em", "i",
            "u", "s", "blockquote", "pre", "code", "ul", "ol", "li", "a", "img", "hr", "table", "thead", "tbody", "tr", "th", "td" });
        sanitizer.AllowedAttributes.Clear();
        sanitizer.AllowedAttributes.UnionWith(new[] { "href", "src", "alt", "title" });
        sanitizer.AllowedSchemes.Clear();
        sanitizer.AllowedSchemes.UnionWith(new[] { "https", "http" });
        var document = new HtmlParser().ParseDocument(sanitizer.Sanitize(html));
        foreach (var element in document.QuerySelectorAll("[href], [src]"))
            foreach (var name in new[] { "href", "src" })
                if (element.HasAttribute(name) && !ArticleRequestValidator.SafeUrl(element.GetAttribute(name)!))
                    element.RemoveAttribute(name);
        return document.Body!.InnerHtml;
    }
    public bool HasContent(string html)
    {
        var body = new HtmlParser().ParseDocument(html).Body!;
        return body.TextContent.Any(c => !char.IsWhiteSpace(c) && !char.IsControl(c)
            && char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.Format)
            || body.QuerySelector("img[src]") is not null;
    }
}
