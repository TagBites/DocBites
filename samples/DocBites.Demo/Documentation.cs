using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace DocBites.Demo
{
    public sealed partial class Documentation
    {
        public const string IndexPage = "index";

        public string Product { get; }
        public string Version { get; }
        public TimeSpan Duration { get; }
        public IReadOnlyDictionary<string, string> Pages { get; }

        public IReadOnlyList<DocumentationEntry> Types { get; }

        public Documentation(string product, string version, IReadOnlyDictionary<string, string> pages, TimeSpan duration)
        {
            Product = product;
            Version = version;
            Pages = pages;
            Duration = duration;
            Types = ReadTypes(pages);
        }


        public string GetPage(string name) => Pages.TryGetValue(name, out var text) ? text : null;

        public byte[] ToArchive()
        {
            using var content = new MemoryStream();

            using (var archive = new ZipArchive(content, ZipArchiveMode.Create, true))
                foreach (var page in Pages)
                {
                    using var writer = new StreamWriter(archive.CreateEntry($"{page.Key}.md").Open(), new UTF8Encoding(false));
                    writer.Write(page.Value);
                }

            return content.ToArray();
        }

        // The index carries the name to show, which the file name lost when it was lowercased.
        private static List<DocumentationEntry> ReadTypes(IReadOnlyDictionary<string, string> pages)
        {
            var types = new List<DocumentationEntry>();
            var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (pages.TryGetValue(IndexPage, out var index))
            {
                var space = string.Empty;

                foreach (var line in index.Split('\n'))
                {
                    var heading = NamespaceHeading().Match(line);
                    if (heading.Success)
                    {
                        space = heading.Groups[1].Value;
                        continue;
                    }

                    var row = TypeRow().Match(line);
                    if (row.Success && pages.ContainsKey(row.Groups[2].Value) && known.Add(row.Groups[2].Value))
                        types.Add(new DocumentationEntry(row.Groups[2].Value, Decode(row.Groups[1].Value.Trim()), space));
                }
            }

            foreach (var page in pages.Keys.Where(x => x != IndexPage && !known.Contains(x)).OrderBy(x => x, StringComparer.Ordinal))
                types.Add(new DocumentationEntry(page, page, string.Empty));

            return types;
        }
        private static string Decode(string text) => text.Replace("&lt;", "<").Replace("&gt;", ">").Replace("&amp;", "&");

        [GeneratedRegex(@"^##\s+(.+?)\s+Namespace\s*$")]
        private static partial Regex NamespaceHeading();

        [GeneratedRegex(@"^\|\s*\[([^\]]+)\]\(([^)\s]+)(?:\s+""[^""]*"")?\)\s*\|")]
        private static partial Regex TypeRow();
    }

    public sealed record DocumentationEntry(string Page, string Name, string Namespace);
}
