using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TagBites.Indexes;
using TagBites.IO;
using TagBites.Reflection;
using TagBites.Text.Markdown;

namespace TagBites.Api.Docs
{
    public class DocumentationBuilder
    {
        private readonly Dictionary<string, (string Title, string Url)> _xrefs = new Dictionary<string, (string Title, string Url)>();

        protected ProductModel Product { get; }
        protected IApiDocumentationReferenceResolver ApiReferenceResolver { get; }

        public string DocsDirectory { get; set; }
        public string MenuFilterFileName { get; set; }

        public string RootUrl { get; set; }
        protected string ApiRootUrl => (RootUrl?.Replace("\\", "/").TrimEnd('/') ?? "") + "/api";
        protected string DocsRootUrl => (RootUrl?.Replace("\\", "/").TrimEnd('/') ?? "") + "/docs";

        public DocumentationBuilder(ProductModel product, IApiDocumentationReferenceResolver apiReferenceResolver)
        {
            Product = product ?? throw new ArgumentNullException(nameof(product));
            ApiReferenceResolver = apiReferenceResolver ?? throw new ArgumentNullException(nameof(apiReferenceResolver));
        }


        public void BuildDocumentation(IFileSystemContainer container, string searchIndexOutput)
        {
            var searchIndex = !string.IsNullOrWhiteSpace(searchIndexOutput)
                ? new SearchIndexBuilder(searchIndexOutput)
                : null;

            try
            {
                // Docs
                if (!string.IsNullOrEmpty(DocsDirectory) && Directory.Exists(DocsDirectory))
                {
                    DocsDirectory = Path.GetFullPath(DocsDirectory);
                    BuildDocsFiles(container, searchIndex);
                }

                // Create Index
                var includes = !string.IsNullOrEmpty(MenuFilterFileName) && File.Exists(MenuFilterFileName)
                    ? new HashSet<string>(File.ReadLines(MenuFilterFileName).Select(x => x.Trim()))
                    : null;

                {
                    var indexDocument = new MarkdownDocument();
                    var list = indexDocument.AddList();
                    list.AddItem(MarkdownText.Link("Summary", ApiRootUrl));

                    var namespaces = Product.Assemblies.SelectMany(x => x.Types).GroupBy(x => x.Namespace).OrderBy(x => x.Key);
                    foreach (var ns in namespaces)
                    {
                        var types = ns.Where(x => includes == null || includes.Contains(x.FullName))
                            .OrderBy(x => x.Name.EndsWith("EventArgs"))
                            .ThenBy(x => x.Name.EndsWith("Exception"))
                            .ThenBy(x => x.Name)
                            .ToList();

                        if (types.Count == 0)
                            continue;

                        indexDocument.AddHeader(6, ns.Key);
                        list = indexDocument.AddList();

                        foreach (var type in types)
                        {
                            var name = type.GetFriendlyName();
                            name = ToWbrWrapName(name);
                            var link = ApiReferenceResolver.Resolve(null, type.GetDocsSignature(), false);

                            list.AddItem(MarkdownText.Link(MarkdownText.Raw(name), link));
                        }
                    }

                    using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(indexDocument.ToString())))
                        container.WriteFileAsync("api/_sidebar.md", ms).Wait();
                }

                // Create Summary
                {
                    var summaryDocument = new MarkdownDocument();
                    var list = summaryDocument.AddSection("API Summary").AddSection("Important Classes").AddList();

                    var types = Product.Assemblies.SelectMany(x => x.Types)
                        .Where(x => !x.Name.EndsWith("EventArgs") && !x.Name.EndsWith("Exception") && (x.Kind == TypeKind.Class || x.Kind == TypeKind.Interface))
                        .Where(x => includes == null || includes.Contains(x.FullName))
                        .OrderBy(x => x.Name);
                    foreach (var type in types)
                    {
                        var name = type.GetFriendlyName();
                        name = ToWbrWrapName(name);
                        var link = ApiReferenceResolver.Resolve(null, type.GetDocsSignature(), false);

                        list.AddItem(MarkdownText.Link(MarkdownText.Raw(name), link));
                    }

                    using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(summaryDocument.ToString())))
                        container.WriteFileAsync("api/_summary.md", ms).Wait();
                }

                // Types
                var builder = new TypeDocumentationBuilder();
                builder.ApiReferenceResolver = ApiReferenceResolver;
                builder.Product = Product;

                foreach (var assembly in Product.Assemblies)
                    foreach (var type in assembly.Types)
                    {
                        var document = new MarkdownDocument();
                        builder.WriteTypeDoc(document, type);

                        var fileName = ApiDocumentationReferenceResolver.CorrectMemberUrlName(type.GetDocsSignatureString().Substring(2)) + ".md";
                        var fileContent = document.ToString();
                        fileContent = ReplaceXrefs(fileContent);

                        using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(fileContent)))
                            container.WriteFileAsync("api/" + fileName, ms).Wait();

                        // Search
                        if (searchIndex != null)
                        {
                            var url = ApiReferenceResolver.Resolve(null, type.GetDocsSignature(), false);
                            searchIndex.Index(url, TypeDocumentationBuilder.GetTypeTitle(type), ToPlainText(TypeDocumentationBuilder.GetTypeText(type)));

                            foreach (var member in type.GetMembers())
                            {
                                url = ApiReferenceResolver.Resolve(null, member.GetDocsSignature(), false);
                                searchIndex.Index(url, TypeDocumentationBuilder.GetMemberTitle(member), ToPlainText(TypeDocumentationBuilder.GetMemberText(member)));
                            }
                        }
                    }
            }
            finally
            {
                searchIndex?.Dispose();
            }
        }

        private void BuildDocsFiles(IFileSystemContainer container, SearchIndexBuilder searchIndex)
        {
            // Docs files live outside the api directory, relative api links need a path prefix
            var relativeResolver = ApiReferenceResolver as ApiDocumentationReferenceResolver;
            if (relativeResolver is { UseRelativeUrls: true })
                relativeResolver.RelativeUrlPrefix = "../api/";

            try
            {
                BuildDocsFilesCore(container, searchIndex);
            }
            finally
            {
                if (relativeResolver != null)
                    relativeResolver.RelativeUrlPrefix = string.Empty;
            }
        }
        private void BuildDocsFilesCore(IFileSystemContainer container, SearchIndexBuilder searchIndex)
        {
            DocsDirectory = DocsDirectory.ToLower();

            // Parse
            var docsFiles = Directory.GetFiles(DocsDirectory, "*.md", SearchOption.AllDirectories).Select(x => x.ToLower()).ToArray();
            var files = new List<(string LocalPath, string ContainerPath, string Url, string Title, string Text)>();

            foreach (var file in docsFiles)
            {
                var text = File.ReadAllText(file);
                var header = ExtractHeader(ref text);

                var title = header.Title ?? GetDisplayName(file);
                var url = GetPath(DocsRootUrl, GetRelativePath(DocsDirectory, Path.ChangeExtension(file, null)));

                if (!string.IsNullOrEmpty(header.Uid))
                {
                    if (!_xrefs.ContainsKey(header.Uid))
                        _xrefs.Add(header.Uid, (title, url));
                    else
                        Console.WriteLine("Error: duplicated uid \"{0}\".", header.Uid);
                }

                var containerPath = GetPath("docs", GetRelativePath(DocsDirectory, file));
                files.Add((file, containerPath, url, title, text));
            }

            // Write
            foreach (var (_, containerPath, url, title, text) in files)
            {
                var text2 = ReplaceXrefs(text);

                using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(text2)))
                    container.WriteFileAsync(containerPath, ms).Wait();

                if (searchIndex != null)
                {
                    var context = ToPlainText(text2);
                    searchIndex.Index(url, title, context);
                }
            }

            // Index
            var map = files.ToDictionary(x => x.LocalPath, x => x.Title);

            var indexDocument = new MarkdownDocument();
            var list = indexDocument.AddList();

            ResolveDocsDirectory(map, list, DocsDirectory, true);

            using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(indexDocument.ToString())))
                container.WriteFileAsync("docs/_sidebar.md", ms).Wait();
        }
        private void ResolveDocsDirectory(IDictionary<string, string> files, MarkdownList list, string directory, bool isRoot)
        {
            if (!files.Any(x => x.Key.StartsWith(directory + "\\")))
                return;

            if (!isRoot)
            {
                var path = Path.Combine(directory, "readme.md");
                var text = MarkdownText.Bold(files.Any(x => x.Key.Equals(path, StringComparison.CurrentCultureIgnoreCase))
                    ? MarkdownText.Link(GetDisplayName(directory), GetPath(DocsRootUrl, GetRelativePath(DocsDirectory, Path.ChangeExtension(path, null))))
                    : GetDisplayName(directory));

                list = list.AddItem(text).AddList();
            }

            foreach (var childDirectory in Directory.GetDirectories(directory).Select(x => x.ToLower()))
                ResolveDocsDirectory(files, list, childDirectory, false);

            var localFiles = files.Where(x => Path.GetDirectoryName(x.Key) == directory);
            foreach (var file in localFiles)
                if (Path.GetFileName(file.Key) != "readme.md")
                    list.AddItem(MarkdownText.Link(file.Value, GetPath(DocsRootUrl, GetRelativePath(DocsDirectory, Path.ChangeExtension(file.Key, null)))));
        }
        private string ReplaceXrefs(string text)
        {
            const string xref = "](xref:";

            StringBuilder sb = null;

            var position = 0;
            var i = 0;

            while (true)
            {
                var next = text.IndexOfWithSingleBackquotesIgnore(xref, i);
                if (next < 0)
                    break;

                if (next > i)
                {
                    var nameStartIndex = text.LastIndexOf('[', next - 1, next - i);
                    if (nameStartIndex >= i && text.IndexOf('\n', nameStartIndex + 1, next - nameStartIndex - 1) < 0)
                    {
                        var uidEndIndex = text.IndexOf(')', next + xref.Length);
                        if (uidEndIndex > 0 && text.IndexOf('\n', next + xref.Length, uidEndIndex - next - xref.Length) < 0)
                        {
                            var name = text.Substring(nameStartIndex + 1, next - nameStartIndex - 1);
                            var uid = text.Substring(next + xref.Length, uidEndIndex - next - xref.Length);
                            string link = null;

                            if (sb == null)
                                sb = new StringBuilder();

                            if (_xrefs.TryGetValue(uid, out var docsItem))
                                link = $"[{(string.IsNullOrEmpty(name) ? docsItem.Title : name)}]({docsItem.Url})";
                            else
                            {
                                foreach (var c in " FPTEM")
                                    if (AssemblyDocumentationMemberSignature.TryParse(c == ' ' ? uid : $"{c}:{uid}", out var signature))
                                    {
                                        link = ApiReferenceResolver.Resolve(null, signature, string.IsNullOrEmpty(name), false);
                                        if (link != null)
                                            break;
                                    }

                                if (link == null && AssemblyDocumentationMemberSignature.TryParse($"T:{uid}", out var signature2))
                                    link = ApiReferenceResolver.Resolve(null, signature2, string.IsNullOrEmpty(name), true);

                                if (link != null && !string.IsNullOrEmpty(name))
                                    link = $"[{name}]({link})";
                            }

                            if (link == null)
                                link = $"Unknown uid ({uid})";

                            sb.Append(text, position, nameStartIndex - position);
                            sb.Append(link);

                            position = uidEndIndex + 1;
                            i = position;
                            continue;
                        }
                    }
                }

                i = next + xref.Length;
            }

            if (sb != null)
            {
                sb.Append(text, position, text.Length - position);
                return sb.ToString();
            }

            return text;
        }

        private static (string Title, string Uid) ExtractHeader(ref string documentText)
        {
            if (string.IsNullOrEmpty(documentText) || !documentText.StartsWith("---"))
                return default;

            // Start '---'
            var startIndex = -1;

            for (var i = 3; i < documentText.Length; i++)
                if (documentText[i] == '\n')
                {
                    startIndex = i + 1;
                    break;
                }
                else if (!char.IsWhiteSpace(documentText[i]))
                    break;

            if (startIndex < 0)
                return default;

            // End '---'
            var endIndex = documentText.IndexOf("---", startIndex, StringComparison.Ordinal);
            var docStartIndex = -1;

            if (endIndex > startIndex && documentText[endIndex - 1] == '\n')
                for (var i = endIndex + 3; i < documentText.Length; i++)
                    if (documentText[i] == '\n')
                    {
                        docStartIndex = i + 1;
                        break;
                    }
                    else if (!char.IsWhiteSpace(documentText[i]))
                        break;

            if (docStartIndex < 0)
                return default;

            // Metadata
            var headerText = documentText.Substring(startIndex, endIndex - startIndex);
            documentText = documentText.Substring(docStartIndex);

            string title = null;
            string uid = null;

            foreach (var line in headerText.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var index = line.IndexOf(':');
                if (index <= 0 || index + 1 == line.Length)
                    continue;

                var name = line.Substring(0, index).Trim();
                var value = line.Substring(index + 1).Trim();

                if (value.Length == 0)
                    continue;

                if (name == "title")
                    title ??= value;
                else if (name == "uid")
                    uid ??= value;
            }

            return (title, uid);
        }

        private string GetRelativePath(string root, string fileName)
        {
            var pathUri = new Uri(fileName);

            // Folders must end in a slash
            if (!root.EndsWith(Path.DirectorySeparatorChar.ToString()))
                root += Path.DirectorySeparatorChar;

            var folderUri = new Uri(root);
            return Uri.UnescapeDataString(folderUri.MakeRelativeUri(pathUri).ToString());
        }
        private string GetPath(string root, string fileName)
        {
            return Path.Combine(root, fileName).Replace("\\", "/");
        }
        private string GetDisplayName(string fileName)
        {
            // ReSharper disable once PossibleNullReferenceException
            var title = Path.GetFileNameWithoutExtension(fileName).Replace("-", " ");

            if (title.Length <= 3)
                return title.ToUpper();

            if (!char.IsLower(title[0]))
                return title;

            return title.Substring(0, 1).ToUpper() + title.Substring(1);
        }

        private string ToWbrWrapName(string name)
        {
            var sb = new StringBuilder(name.Length * 2);

            for (var i = 0; i < name.Length; i++)
            {
                if (i > 0 && char.IsUpper(name[i]) && !char.IsUpper(name[i - 1]))
                    sb.Append("<wbr>");

                sb.Append(name[i]);
            }

            return sb.ToString();
        }
        private string ToPlainText(string text)
        {
            return Markdig.Markdown.ToPlainText(text);
        }
    }
}
