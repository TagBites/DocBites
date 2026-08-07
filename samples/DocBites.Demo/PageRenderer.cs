using System.Text.RegularExpressions;
using Markdig;

namespace DocBites.Demo
{
    public static partial class PageRenderer
    {
        private static readonly MarkdownPipeline s_pipeline = new MarkdownPipelineBuilder()
            .UseAdvancedExtensions()
            .Build();

        public static string ToHtml(string markdown, Documentation documentation)
        {
            var html = Markdown.ToHtml(markdown, s_pipeline);

            return Link().Replace(html, match =>
            {
                var address = match.Groups[1].Value;
                var rest = match.Groups[2].Value;

                if (address.StartsWith("http://", StringComparison.Ordinal) || address.StartsWith("https://", StringComparison.Ordinal))
                    return $"<a href=\"{address}\"{rest} target=\"_blank\" rel=\"noopener\">";

                if (address.StartsWith('#'))
                    return match.Value;

                var separator = address.IndexOf('#');
                var page = separator < 0 ? address : address[..separator];
                var anchor = separator < 0 ? string.Empty : address[(separator + 1)..];

                return documentation.Pages.ContainsKey(Uri.UnescapeDataString(page))
                    ? $"<a href=\"#\" data-page=\"{page}\" data-anchor=\"{anchor}\"{rest}>"
                    : $"<a href=\"#\"{rest}>";
            });
        }

        [GeneratedRegex("<a href=\"([^\"]*)\"([^>]*)>")]
        private static partial Regex Link();
    }
}
