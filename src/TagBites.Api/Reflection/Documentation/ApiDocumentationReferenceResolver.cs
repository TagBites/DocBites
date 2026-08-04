using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TagBites.Text.Markdown;

namespace TagBites.Reflection
{
    public class ApiDocumentationReferenceResolver : IApiDocumentationReferenceResolver
    {
        private string _defaultApiUrlRoot = "https://docs.microsoft.com/dotnet/api/";
        private readonly List<AssemblyItem> _items = new List<AssemblyItem>();

        public string DefaultApiUrlRoot
        {
            get => _defaultApiUrlRoot;
            set => _defaultApiUrlRoot = CorrectUrlRoot(value, nameof(value));
        }

        /// <summary>
        /// Gets or sets a value indicating whether links to registered assemblies skip the url root.
        /// External references keep their absolute address. Default: <c>false</c>.
        /// </summary>
        public bool UseRelativeUrls { get; set; }

        /// <summary>
        /// Gets or sets the prefix of relative urls, used when the linking document is outside the api directory.
        /// </summary>
        public string RelativeUrlPrefix { get; set; } = string.Empty;


        public string Resolve(AssemblyDocumentationMemberSignature declaringMember, AssemblyDocumentationMemberSignature reference, bool withName, bool returnDefaultAddress)
        {
            // TODO
            // Dictionary<TKey,TValue>.ICollection<KeyValuePair<TKey,TValue>>.Contains(KeyValuePair<TKey,TValue>) Method 
            // /api/system.collections.generic.dictionary-2.system-collections-generic-icollection-system-collections-generic-keyvaluepair-tkey-tvalue---contains

            if (string.IsNullOrEmpty(reference.FullTypeName))
                return null;

            // ReSharper disable once InconsistentlySynchronizedField
            var item = _items.FirstOrDefault(x => x.Types.Contains(reference.FullTypeName));
            if (item == null && !returnDefaultAddress)
                return null;

            var urlRoot = item?.ApiUrlRoot ?? DefaultApiUrlRoot;
            if (UseRelativeUrls && item != null)
                urlRoot = RelativeUrlPrefix ?? string.Empty;

            var membersInSeparateAddress = item?.MembersInSeparateAddress ?? false;

            // A page holds one type, so its own anchors carry the member alone, while the docs of the framework repeat the full name
            var anchor = item != null
                ? GetMemberAnchorName(reference)
                : GetAnchorName(reference.SignatureWithoutKind);

            var url = reference.Kind == AssemblyDocumentationMemberKind.Type
                ? $"{urlRoot}{CorrectMemberUrlName(reference.FullMemberName)}"
                : membersInSeparateAddress
                    ? $"{urlRoot}{CorrectMemberUrlName(reference.FullMemberName)}#{anchor}"
                    : $"{urlRoot}{CorrectMemberUrlName(reference.FullTypeName)}#{anchor}";
            if (!withName)
                return url;

            reference.SetGenericParameterNames(GetGenericParameterNames(reference, item));

            var name = reference.GetMinimalInvokable(declaringMember).Replace(",", ", ");
            return MarkdownText.Link(MarkdownText.Raw(name), url, reference.FullInvokable).Markdown;
        }

        public void AddAssembly(AssemblyModel assembly, string apiUrlRoot, bool membersInSeparateAddress)
        {
            if (assembly == null)
                throw new ArgumentNullException(nameof(assembly));

            apiUrlRoot = CorrectUrlRoot(apiUrlRoot, nameof(apiUrlRoot));

            var item = new AssemblyItem(assembly, apiUrlRoot, membersInSeparateAddress);

            lock (_items)
                _items.Add(item);
        }

        private static IList<string> GetGenericParameterNames(AssemblyDocumentationMemberSignature reference, AssemblyItem item)
        {
            if (item != null)
            {
                if (reference.Kind == AssemblyDocumentationMemberKind.Type)
                {
                    if (item.TypeModels.TryGetValue(reference.FullTypeName, out var type))
                        return type.GenericParameters.Select(x => x.Name).ToList();
                }
                else if (item.Members.TryGetValue(reference.Signature, out var member))
                {
                    var names = (member.DeclaringType as TypeModel)?.GenericParameters.Select(x => x.Name).ToList() ?? new List<string>();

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

        private static string CorrectUrlRoot(string urlRoot, string argumentName)
        {
            if (string.IsNullOrEmpty(urlRoot))
                throw new ArgumentException("Argument can not be null or empty.", argumentName);

            urlRoot = urlRoot.Replace("\\", "/");
            if (urlRoot[urlRoot.Length - 1] != '/')
                urlRoot += '/';

            return urlRoot;
        }
        internal static string GetMemberAnchorName(AssemblyDocumentationMemberSignature reference)
        {
            var signature = reference.SignatureWithoutKind;
            var declaringType = reference.FullTypeName + ".";

            return GetAnchorName(signature.StartsWith(declaringType, StringComparison.Ordinal)
                ? signature.Substring(declaringType.Length)
                : signature);
        }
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
                        else if (text.Length > 0 && text[text.Length - 1] != '-')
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

                text[i] = c;
            }

            return new string(text);
        }

        private class AssemblyItem
        {
            private HashSet<string> _types;
            private Dictionary<string, TypeModel> _typeModels;
            private Dictionary<string, MemberModel> _members;

            public AssemblyModel Assembly { get; }
            public string ApiUrlRoot { get; }
            public bool MembersInSeparateAddress { get; }

            public HashSet<string> Types
            {
                get
                {
                    if (_types == null)
                        _types = new HashSet<string>(Assembly.Types.Select(x => x.FullName));

                    return _types;
                }
            }
            public Dictionary<string, TypeModel> TypeModels
            {
                get
                {
                    if (_typeModels == null)
                    {
                        _typeModels = new Dictionary<string, TypeModel>();

                        foreach (var type in Assembly.Types)
                            _typeModels[type.FullName] = type;
                    }

                    return _typeModels;
                }
            }
            public Dictionary<string, MemberModel> Members
            {
                get
                {
                    if (_members == null)
                    {
                        _members = new Dictionary<string, MemberModel>();

                        // An assembly may hold members sharing one documentation identifier, the first one wins
                        foreach (var member in CollectionHelper.GetRecursive<MemberModel>(Assembly.Types, x => (x as TypeModel)?.GetMembers()))
                            _members.TryAdd(member.GetDocsSignatureString(), member);
                    }

                    return _members;
                }
            }

            public AssemblyItem(AssemblyModel assembly, string apiUrlRoot, bool membersInSeparateAddress)
            {
                Assembly = assembly;
                ApiUrlRoot = apiUrlRoot;
                MembersInSeparateAddress = membersInSeparateAddress;
            }
        }
    }
}
