using System.Text;
using DocBites.Utils;
using TagBites.Text.Markdown;

namespace DocBites.Reflection
{
    public class ApiDocumentationReferenceResolver : IApiDocumentationReferenceResolver
    {
        private readonly List<AssemblyItem> _items = [];
        private readonly List<ExternalItem> _external = [];

        public string DefaultApiUrlRoot { get; set => field = CorrectUrlRoot(value); } = "https://docs.microsoft.com/dotnet/api/";

        /// <summary>
        /// Gets or sets a value indicating whether links to registered assemblies skip the url root.
        /// External references keep their absolute address. Default: <c>false</c>.
        /// </summary>
        public bool UseRelativeUrls { get; set; }

        /// <summary>
        /// Gets or sets the test telling whether a type or member of a registered assembly is documented.
        /// A reference to one that is not documented carries its name without a link.
        /// </summary>
        public Predicate<MemberModel> IsDocumented { get; set; }

        /// <summary>
        /// Gets or sets the extension appended to a link between pages, with or without the leading dot.
        /// An empty value leaves the address without one.
        /// </summary>
        public string LinkExtension
        {
            get;
            set => field = string.IsNullOrEmpty(value) ? string.Empty : "." + value.TrimStart('.');
        } = string.Empty;


        public string Resolve(AssemblyDocumentationMemberSignature declaringMember, AssemblyDocumentationMemberSignature reference, bool withName, bool returnDefaultAddress)
        {
            if (string.IsNullOrEmpty(reference.FullTypeName))
                return null;

            // ReSharper disable once InconsistentlySynchronizedField
            var item = _items.FirstOrDefault(x => x.Types.Contains(reference.FullTypeName));
            if (item == null && !returnDefaultAddress)
                return null;

            var external = item == null ? GetExternalUrlRoot(reference.FullTypeName) : null;
            if (item == null && external == null && !IsFrameworkNamespace(reference.FullTypeName))
                return withName ? GetName(declaringMember, reference, null) : null;

            if (item != null && !IsReferenceDocumented(reference, item))
                return withName ? GetName(declaringMember, reference, item) : null;

            var urlRoot = item?.ApiUrlRoot ?? external ?? DefaultApiUrlRoot;
            if (UseRelativeUrls && item != null)
                urlRoot = string.Empty;

            var anchor = GetAnchorName(reference.SignatureWithoutKind);

            var extension = item != null ? LinkExtension : string.Empty;

            var url = reference.Kind == AssemblyDocumentationMemberKind.Type
                ? $"{urlRoot}{CorrectMemberUrlName(reference.FullMemberName)}{extension}"
                : $"{urlRoot}{CorrectMemberUrlName(reference.FullTypeName)}{extension}#{anchor}";
            if (!withName)
                return url;

            var name = GetName(declaringMember, reference, item);
            return MarkdownText.Link(MarkdownText.Raw(name), url, reference.FullInvokable).Markdown;
        }
        private string GetName(AssemblyDocumentationMemberSignature declaringMember, AssemblyDocumentationMemberSignature reference, AssemblyItem item)
        {
            reference.SetGenericParameterNames(GetGenericParameterNames(reference, item));

            return reference.GetMinimalInvokable(declaringMember).Replace(",", ", ");
        }
        private string GetExternalUrlRoot(string fullTypeName)
        {
            foreach (var item in _external)
                if (fullTypeName.Length > item.NamespacePrefix.Length
                    && fullTypeName[item.NamespacePrefix.Length] == '.'
                    && fullTypeName.StartsWith(item.NamespacePrefix, StringComparison.Ordinal))
                    return item.ApiUrlRoot;

            return null;
        }
        private static bool IsFrameworkNamespace(string fullTypeName)
        {
            return fullTypeName.StartsWith("System.", StringComparison.Ordinal)
                   || fullTypeName.StartsWith("Microsoft.", StringComparison.Ordinal);
        }
        private bool IsReferenceDocumented(AssemblyDocumentationMemberSignature reference, AssemblyItem item)
        {
            if (IsDocumented == null)
                return true;

            if (item.TypeModels.TryGetValue(reference.FullTypeName, out var type) && !IsDocumented(type))
                return false;

            return reference.Kind == AssemblyDocumentationMemberKind.Type
                   || !item.Members.TryGetValue(reference.Signature, out var member)
                   || IsDocumented(member);
        }

        /// <summary>
        /// Documentation of another product, written under <paramref name="apiUrlRoot"/> the way this
        /// generator addresses its own pages. A type of <paramref name="namespacePrefix"/> that no
        /// registered assembly holds links there, and the longest matching prefix wins.
        /// </summary>
        public void AddExternalDocumentation(string namespacePrefix, string apiUrlRoot)
        {
            ArgumentNullException.ThrowIfNull(namespacePrefix);

            _external.Add(new ExternalItem(namespacePrefix.Trim(), CorrectUrlRoot(apiUrlRoot)));
            _external.Sort((x, y) => y.NamespacePrefix.Length.CompareTo(x.NamespacePrefix.Length));
        }
        public void AddAssembly(AssemblyModel assembly, string apiUrlRoot)
        {
            if (assembly == null)
                throw new ArgumentNullException(nameof(assembly));

            apiUrlRoot = CorrectUrlRoot(apiUrlRoot);

            var item = new AssemblyItem(assembly, apiUrlRoot);

            lock (_items)
                _items.Add(item);
        }

        private static List<string> GetGenericParameterNames(AssemblyDocumentationMemberSignature reference, AssemblyItem item)
        {
            if (item != null)
            {
                if (reference.Kind == AssemblyDocumentationMemberKind.Type)
                {
                    if (item.TypeModels.TryGetValue(reference.FullTypeName, out var type))
                        return [.. type.GenericParameters.Select(x => x.Name)];
                }
                else if (item.Members.TryGetValue(reference.Signature, out var member))
                {
                    var names = (member.DeclaringType as TypeModel)?.GenericParameters.Select(x => x.Name).ToList() ?? [];

                    if (member is MethodModel method)
                        names.AddRange(method.GenericParameters.Select(x => x.Name));

                    return names;
                }
            }

            // Framework types are not part of the model, only their parameter names are read from the runtime
            var runtimeType = Type.GetType(reference.FullTypeName);
            return runtimeType is { IsGenericTypeDefinition: true }
                ? runtimeType.GetGenericArguments().Select(x => x.Name).ToList()
                : null;
        }

        private static string CorrectUrlRoot(string urlRoot)
        {
            // An empty root leaves the file name alone, which is what a relative link needs
            if (string.IsNullOrEmpty(urlRoot))
                return string.Empty;

            urlRoot = urlRoot.Replace("\\", "/");
            if (urlRoot[^1] != '/')
                urlRoot += '/';

            return urlRoot;
        }
        internal static string GetMemberAnchorName(AssemblyDocumentationMemberSignature reference) => GetAnchorName(reference.SignatureWithoutKind);
        internal static string GetAnchorName(string memberSignature)
        {
            var text = new StringBuilder(memberSignature.Length + 8);

            foreach (var c in memberSignature)
                switch (c)
                {
                    case '{': text.Append("(("); break;
                    case '}': text.Append("))"); break;
                    case '[': text.Append('('); break;
                    case ']': text.Append(')'); break;
                    case '(':
                    case ')':
                    case '@':
                        text.Append(c);
                        break;

                    default:
                        if (char.IsLetterOrDigit(c))
                            text.Append(char.ToLowerInvariant(c));
                        else if (text.Length > 0 && text[^1] != '-')
                            text.Append('-');
                        break;
                }

            return text.ToString();
        }
        internal static string CorrectMemberUrlName(string memberName)
        {
            var text = memberName.ToArray();

            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (c == '`')
                    c = '-';
                else if (!char.IsLetterOrDigit(c) && c != '.')
                    c = '_';

                text[i] = char.ToLowerInvariant(c);
            }

            return new string(text);
        }

        private sealed record ExternalItem(string NamespacePrefix, string ApiUrlRoot);

        private class AssemblyItem(AssemblyModel assembly, string apiUrlRoot)
        {
            private AssemblyModel Assembly { get; } = assembly;
            public string ApiUrlRoot { get; } = apiUrlRoot;

            public HashSet<string> Types => field ??= [.. Assembly.Types.Select(x => x.FullName)];
            public Dictionary<string, TypeModel> TypeModels
            {
                get
                {
                    if (field == null)
                    {
                        field = new Dictionary<string, TypeModel>();

                        foreach (var type in Assembly.Types)
                            field[type.FullName] = type;
                    }

                    return field;
                }
            }
            public Dictionary<string, MemberModel> Members
            {
                get
                {
                    if (field == null)
                    {
                        field = new Dictionary<string, MemberModel>();

                        // An assembly may hold members sharing one documentation identifier, the first one wins
                        foreach (var member in CollectionHelper.GetRecursive<MemberModel>(Assembly.Types, x => (x as TypeModel)?.GetMembers()))
                            field.TryAdd(member.GetDocsSignatureString(), member);
                    }

                    return field;
                }
            }
        }
    }
}
