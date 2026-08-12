using System.ComponentModel;
using System.Text;
using DocBites.Reflection;
using TagBites.IO;
using TagBites.Text.Markdown;

namespace DocBites.Docs
{
    public class DocumentationBuilder(ProductModel product, IApiDocumentationReferenceResolver apiReferenceResolver)
    {
        protected ProductModel Product { get; } = product ?? throw new ArgumentNullException(nameof(product));
        protected IApiDocumentationReferenceResolver ApiReferenceResolver { get; } = apiReferenceResolver ?? throw new ArgumentNullException(nameof(apiReferenceResolver));

        public bool TitleHeaders { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether types and members marked with <see cref="EditorBrowsableState.Never"/> are documented.
        /// Default: <c>false</c>.
        /// </summary>
        public bool IncludeHidden { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether types and members marked with <see cref="ObsoleteAttribute"/> are documented.
        /// Default: <c>false</c>.
        /// </summary>
        public bool IncludeObsolete { get; set; }

        /// <summary>
        /// Gets or sets the only types and namespaces written to the documentation.
        /// Empty leaves every type in.
        /// </summary>
        public TypeNamePatterns IncludeTypes { get; set; }

        /// <summary>
        /// Gets or sets the types and namespaces left out of the documentation.
        /// A type left out here goes even when <see cref="IncludeTypes"/> names it.
        /// </summary>
        public TypeNamePatterns ExcludeTypes { get; set; }


        public void BuildDocumentation(DirectoryLink directory)
        {
            ArgumentNullException.ThrowIfNull(directory);

            // Index
            var indexDocument = new MarkdownDocument();

            var namespaces = Product.Assemblies.SelectMany(x => x.Types)
                .Where(IsDocumented)
                .GroupBy(x => x.GetFriendlyNamespace())
                .OrderBy(x => x.Key);

            foreach (var ns in namespaces)
            {
                var section = indexDocument.AddSection(2, ns.Key + " Namespace");

                WriteIndexTypes(section, "Classes", ns.Where(x => x.Kind == TypeKind.Class && !IsEventType(x)));
                WriteIndexTypes(section, "Delegates and event arguments", ns.Where(IsEventType));
                WriteIndexTypes(section, "Structs", ns.Where(x => x.Kind == TypeKind.ValueType));
                WriteIndexTypes(section, "Interfaces", ns.Where(x => x.Kind == TypeKind.Interface));
                WriteIndexTypes(section, "Enums", ns.Where(x => x.Kind == TypeKind.Enum));
            }

            WriteDocument(directory, "index.md", indexDocument);

            // Types
            var builder = new TypeDocumentationBuilder
            {
                ApiReferenceResolver = ApiReferenceResolver,
                Product = Product,
                IncludeTitleHeader = TitleHeaders,
                IncludeHidden = IncludeHidden,
                IncludeObsolete = IncludeObsolete
            };

            foreach (var assembly in Product.Assemblies)
                foreach (var type in assembly.Types.Where(IsDocumented))
                {
                    var document = new MarkdownDocument();
                    builder.WriteTypeDoc(document, type);

                    var fileName = ApiDocumentationReferenceResolver.CorrectMemberUrlName(type.GetDocsSignatureString()[2..]) + ".md";

                    WriteDocument(directory, fileName, document);
                }
        }

        /// <summary>
        /// Returns a value indicating whether the given type or member is written to the documentation.
        /// </summary>
        public bool IsDocumented(MemberModel member)
        {
            return (IncludeHidden || member.Browsable != EditorBrowsableState.Never)
                   && (IncludeObsolete || !member.IsObsolete)
                   && (member is not TypeModel type || IsSelected(type.FullName));
        }
        private bool IsSelected(string fullTypeName)
        {
            if (IncludeTypes?.IsEmpty == false && !IncludeTypes.Matches(fullTypeName))
                return false;

            return ExcludeTypes?.Matches(fullTypeName) != true;
        }
        // A delegate and the arguments it carries read together, whatever the kind says
        private static bool IsEventType(TypeModel type)
        {
            return type.Kind == TypeKind.Delegate
                   || type.Kind == TypeKind.Class && type.Name.EndsWith("EventArgs", StringComparison.Ordinal);
        }
        private static void WriteDocument(DirectoryLink directory, string fileName, MarkdownDocument document)
        {
            using (var stream = directory.GetFile(fileName).OpenWrite())
            using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
                document.WriteTo(writer);
        }
        private void WriteIndexTypes(MarkdownContentElement section, string name, IEnumerable<TypeModel> types)
        {
            var items = types.OrderBy(x => x.Name).ToList();
            if (items.Count == 0)
                return;

            var table = section.AddTable();
            table.WithHeader(name, MarkdownTableColumnAlignment.Left);
            table.WithHeader(string.Empty, MarkdownTableColumnAlignment.Left);

            foreach (var type in items)
            {
                var url = ApiReferenceResolver.Resolve(null, type.GetDocsSignature(), false);
                var link = MarkdownText.Link(MarkdownText.Raw(EscapeHtml(type.GetFriendlyName())), url, type.GetFriendlyName(FriendlyNameOptions.Full));

                table.WithRow(link, string.IsNullOrEmpty(type.Summary) ? MarkdownText.Empty : MarkdownText.Raw(EscapeHtml(type.Summary)));
            }
        }

        private static string EscapeHtml(string html) => TypeDocumentationBuilder.EscapeHtml(html);
    }
}
