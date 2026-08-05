using System.Collections.Generic;
using System.Linq;
using System.Text;
using TagBites.Reflection;
using TagBites.Text.Markdown;

namespace TagBites.Api.Docs
{
    public class TypeDocumentationBuilder
    {
        private Dictionary<string, TypeModel> _typeMap;
        private Dictionary<string, List<TypeModel>> _derivedMap;

        private bool HideInternalAccess { get; } = true;

        public CodeLanguage Language { get; set; } = CodeLanguageProvider.Default.Name;
        public IApiDocumentationReferenceResolver ApiReferenceResolver { get; set; }
        public ProductModel Product { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether a type page starts with a h1 title header.
        /// When disabled the sections start at h2. Default: <c>false</c>.
        /// </summary>
        public bool IncludeTitleHeader { get; set; }


        public void WriteTypeDoc(MarkdownDocument document, TypeModel type)
        {
            var section = IncludeTitleHeader
                ? (MarkdownContentElement)document.AddSection(type.GetFriendlyName(Language))
                : document;

            var header = "Namespace: " + MarkdownText.Bold(type.GetFriendlyNamespace(true, Language))
                + MarkdownText.LineBreak + "Assembly: " + MarkdownText.Bold(type.Assembly.Name);

            if (!string.IsNullOrEmpty(Product?.Name))
            {
                var name = string.IsNullOrEmpty(Product.Version)
                    ? Product.Name
                    : Product.Name + " v. " + Product.Version;
                var address = "https://www.nuget.org/packages/" + Product.Name
                    + (string.IsNullOrEmpty(Product.Version) ? string.Empty : "/" + Product.Version);

                header += MarkdownText.LineBreak + "Product: " + MarkdownText.Link(name, address);
            }

            section.AddParagraph(header);

            if (!string.IsNullOrEmpty(type.Summary))
                section.AddParagraph(MarkdownText.Raw(EscapeHtml(type.Summary)));
            section.AddCode(Language.ToString().ToLower(), type.GetFriendlySignature(MemberFriendlySignatureOptions.Full));

            // Inheritance
            if (type.Kind == TypeKind.Class && type.BaseType != null)
            {
                var chain = new List<string> { type.GetFriendlyName() };
                for (var baseType = type.BaseType; baseType != null; baseType = ResolveTypeModel(baseType)?.BaseType)
                    chain.Insert(0, GetTypeLink(baseType));

                section.AddParagraph(MarkdownText.Raw("Inheritance: " + EscapeHtml(string.Join(" → ", chain))));
            }

            WriteFrameworks(section, type);

            // Derived
            var derived = GetDerivedTypes(type);
            if (derived.Count > 0)
            {
                section.AddParagraph(MarkdownText.Raw("Derived:"));

                var list = section.AddList();
                foreach (var derivedType in derived)
                    list.AddItem(MarkdownText.Raw(EscapeHtml(GetTypeLink(derivedType))));
            }

            if (!string.IsNullOrEmpty(type.Examples))
                section.AddSection(2, "Examples").AddParagraph(MarkdownText.Raw(EscapeHtml(type.Examples)));

            if (!string.IsNullOrEmpty(type.Remarks))
                section.AddSection(2, "Remarks").AddParagraph(MarkdownText.Raw(EscapeHtml(type.Remarks)));

            WriteMembers(section, "Constructors", type.GetConstructors().ToList());

            if (type.Kind == TypeKind.Enum)
                WriteEnumFields(section, type);
            else
                WriteMembers(section, "Fields", type.Fields);
            WriteMembers(section, "Properties", type.GetNamedProperties().ToList());
            WriteMembers(section, "Indexers", type.GetIndexers().ToList());
            WriteMembers(section, "Methods", type.GetNamedMethods().ToList());
            WriteMembers(section, "Events", type.Events);
        }
        private void WriteMembers<T>(MarkdownContentElement typeSection, string name, IList<T> members) where T : MemberModel
        {
            if (members.Count == 0)
                return;

            var membersSection = typeSection.AddSection(2, name);

            foreach (var member in members)
            {
                var section = membersSection.AddSection(member.GetFriendlyName()).SetCustomId(ApiDocumentationReferenceResolver.GetMemberAnchorName(member.GetDocsSignature()));

                if (!string.IsNullOrEmpty(member.Summary))
                    section.AddParagraph(MarkdownText.Raw(EscapeHtml(member.Summary)));

                section.AddCode(Language.ToString().ToLower(), member.GetFriendlySignature(MemberFriendlySignatureOptions.WithoutNamespaces));

                WriteFrameworks(section, member);

                if (member is MethodModel m)
                {
                    var documentedTypeParameters = m.GenericParameters.Where(x => !string.IsNullOrEmpty(x.Summary)).ToList();
                    if (documentedTypeParameters.Count > 0)
                    {
                        var list = section.AddSection("Type Parameters").AddList();

                        foreach (var parameter in documentedTypeParameters)
                            list.AddItem(MarkdownText.Raw($"`{parameter.Name}`  \n{EscapeHtml(parameter.Summary)}"));
                    }

                    if (m.Parameters.Count > 0)
                    {
                        var list = section.AddSection("Parameters").AddList();

                        foreach (var p in m.Parameters)
                        {
                            var parameterType = p.ParameterType;
                            var modifier = string.Empty;

                            if (parameterType is SpecializedTypeReferenceModel { IsByReference: true } byReference)
                            {
                                modifier = p.IsOut ? "out " : p.IsIn ? "in " : "ref ";
                                parameterType = byReference.Element;
                            }

                            var text = $"`{p.Name}` {modifier}{EscapeHtml(GetTypeLink(parameterType))}";

                            if (!string.IsNullOrEmpty(p.Summary))
                                text += "  \n" + EscapeHtml(p.Summary);

                            list.AddItem(MarkdownText.Raw(text));
                        }
                    }
                }

                WriteResultType(section, member);

                if (member.Exceptions is { Count: > 0 })
                {
                    var list = section.AddSection("Exceptions").AddList();

                    foreach (var exception in member.Exceptions)
                    {
                        var text = string.IsNullOrEmpty(exception.Description)
                            ? exception.Type
                            : $"{exception.Type} - {exception.Description}";

                        list.AddItem(MarkdownText.Raw(EscapeHtml(text)));
                    }
                }

                if (!string.IsNullOrEmpty(member.Examples))
                    section.AddSection("Examples").AddParagraph(MarkdownText.Raw(EscapeHtml(member.Examples)));

                if (!string.IsNullOrEmpty(member.Remarks))
                    section.AddSection("Remarks").AddParagraph(MarkdownText.Raw(EscapeHtml(member.Remarks)));
            }
        }

        public static string GetTypeTitle(TypeModel member)
        {
            return member.GetFriendlyName();
        }
        public static string GetTypeText(TypeModel member)
        {
            var sb = new StringBuilder();

            if (!string.IsNullOrEmpty(member.Summary))
                sb.Append(member.Summary);

            return sb.ToString();
        }

        public static string GetMemberTitle(MemberModel member)
        {
            var name = member.GetFriendlyName(FriendlyNameOptions.Normal);
            var idx = name.IndexOf('(');

            return member.DeclaringType.GetFriendlyName() + "." + (idx < 0 ? name : name.Substring(0, idx));
        }
        public static string GetMemberText(MemberModel member)
        {
            var sb = new StringBuilder();

            if (!string.IsNullOrEmpty(member.Summary))
                sb.Append(member.Summary);

            if (member is MethodModel m && m.Parameters.Count > 0 && m.Parameters.Any(x => !string.IsNullOrEmpty(x.Summary)))
            {
                if (sb.Length > 0)
                    sb.Append(' ');

                sb.Append("Parameters: ");

                for (var i = 0; i < m.Parameters.Count; i++)
                {
                    if (i > 0)
                        sb.Append("; ");

                    var p = m.Parameters[i];
                    sb.AppendFormat("{0} - {1}", p.Name, p.Summary);
                }
            }

            return sb.ToString();
        }

        private string GetTypeLink(ITypeReferenceModel type)
        {
            var isNullable = type.IsSystemNullable();
            if (isNullable)
                type = type.Arguments[0];

            string link;

            if (type.IsSystemValueTuple())
            {
                link = "(" + string.Join(", ", type.Arguments.Select(GetTypeLink)) + ")";
            }
            else
            {
                var typeUrl = ApiReferenceResolver.GetUrl(type);
                var name = type.GetFriendlyName();

                var argumentIndex = name.IndexOf('<');
                if (argumentIndex > 0)
                    name = name.Substring(0, argumentIndex);

                var fullName = type.GetFriendlyName(FriendlyNameOptions.Full);
                link = string.IsNullOrEmpty(typeUrl)
                    ? name
                    : MarkdownText.Link(MarkdownText.Raw(name), typeUrl, fullName == name ? null : fullName).Markdown;

                if (type.Arguments.Count > 0)
                {
                    var types = type.Arguments.Select(x => GetTypeLink(x));
                    link = link + "<" + string.Join(", ", types) + ">";
                }
            }

            if (isNullable)
                link += "?";

            return link;
        }

        private void WriteResultType(MarkdownContentElement section, MemberModel member)
        {
            var resultType = member is MethodModel { IsConstructor: true } ? null : member.ResultType;
            if (resultType is { Namespace: "System", Name: "Void" })
                resultType = null;

            if (resultType == null)
                return;

            var typeLink = GetTypeLink(resultType);
            if (string.IsNullOrEmpty(typeLink))
                return;

            var name = member switch
            {
                PropertyModel => "Property Value",
                FieldModel => "Field Value",
                EventModel => "Event Type",
                _ => "Returns"
            };

            var resultSection = section.AddSection(name);
            resultSection.AddParagraph(MarkdownText.Raw(EscapeHtml(typeLink)));

            if (!string.IsNullOrEmpty(member.Returns))
                resultSection.AddParagraph(MarkdownText.Raw(EscapeHtml(member.Returns)));
        }

        private static void WriteFrameworks(MarkdownContentElement section, MemberModel member)
        {
            if (member.Frameworks is not { Count: > 0 })
                return;

            // A member of a type limited to the same targets adds nothing, the type already states it
            if (member is not TypeModel && (member.DeclaringType as TypeModel)?.Frameworks?.SequenceEqual(member.Frameworks) == true)
                return;

            section.AddParagraph("Available in: " + string.Join(", ", member.Frameworks));
        }

        private void WriteEnumFields(MarkdownContentElement typeSection, TypeModel type)
        {
            if (type.Fields.Count == 0)
                return;

            var fieldsSection = typeSection.AddSection(2, "Fields");

            foreach (var field in type.Fields)
            {
                var section = fieldsSection.AddSection(field.GetFriendlyName()).SetCustomId(ApiDocumentationReferenceResolver.GetMemberAnchorName(field.GetDocsSignature()));

                if (!string.IsNullOrEmpty(field.Summary))
                    section.AddParagraph(MarkdownText.Raw(EscapeHtml(field.Summary)));

                section.AddCode(Language.ToString().ToLower(), $"{field.Name} = {field.EnumInitialValue}");
            }
        }

        private IList<TypeModel> GetDerivedTypes(TypeModel type)
        {
            if (_derivedMap == null)
            {
                _derivedMap = new Dictionary<string, List<TypeModel>>();

                if (Product != null)
                    foreach (var productType in Product.GetTypes())
                    {
                        var baseSignature = productType.BaseType?.Signature;
                        if (baseSignature == null)
                            continue;

                        if (!_derivedMap.TryGetValue(baseSignature, out var list))
                            _derivedMap[baseSignature] = list = new List<TypeModel>();

                        list.Add(productType);
                    }

                foreach (var list in _derivedMap.Values)
                    list.Sort((x, y) => string.CompareOrdinal(x.Name, y.Name));
            }

            return _derivedMap.TryGetValue(type.Signature, out var derived) ? derived : (IList<TypeModel>)System.Array.Empty<TypeModel>();
        }

        private TypeModel ResolveTypeModel(ITypeReferenceModel type)
        {
            if (type is TypeModel model)
                return model;
            if (Product == null || type?.Signature == null)
                return null;

            if (_typeMap == null)
            {
                _typeMap = new Dictionary<string, TypeModel>();
                foreach (var productType in Product.GetTypes())
                    _typeMap.TryAdd(productType.Signature, productType);
            }

            return _typeMap.TryGetValue(type.Signature, out var resolved) ? resolved : null;
        }

        internal static string EscapeHtml(string html)
        {
            if (string.IsNullOrEmpty(html) || (html.IndexOf('<') < 0 && html.IndexOf('>') < 0))
                return html;

            // Content of a `code span` stays as typed, the renderer shows it literally
            var parts = html.Split('`');
            for (var i = 0; i < parts.Length; i += 2)
                parts[i] = parts[i].Replace("<", "&lt;").Replace(">", "&gt;");

            return string.Join("`", parts);
        }
    }
}
