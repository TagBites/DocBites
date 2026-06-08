using System;
using System.Collections.Generic;
using System.Linq;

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

            var url = reference.Kind == AssemblyDocumentationMemberKind.Type
                ? $"{urlRoot}{CorrectMemberUrlName(reference.FullMemberName)}"
                : membersInSeparateAddress
                    ? $"{urlRoot}{CorrectMemberUrlName(reference.FullMemberName)}#{CorrectMemberUrlName(reference.SignatureWithoutKind)}"
                    : $"{urlRoot}{CorrectMemberUrlName(reference.FullTypeName)}#{CorrectMemberUrlName(reference.SignatureWithoutKind)}";
            if (!withName)
                return url;

            var name = reference.GetMinimalInvokable(declaringMember).Replace(",", ", ");
            return $"[{name}]({url} '{reference.FullInvokable}')";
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

        private static string CorrectUrlRoot(string urlRoot, string argumentName)
        {
            if (string.IsNullOrEmpty(urlRoot))
                throw new ArgumentException("Argument can not be null or empty.", argumentName);

            urlRoot = urlRoot.Replace("\\", "/");
            if (urlRoot[urlRoot.Length - 1] != '/')
                urlRoot += '/';

            return urlRoot;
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
            public Dictionary<string, MemberModel> Members
            {
                get
                {
                    if (_members == null)
                        _members = CollectionHelper.GetRecursive<MemberModel>(Assembly.Types, x => (x as TypeModel)?.GetMembers()).ToDictionary(x => x.GetDocsSignatureString());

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
