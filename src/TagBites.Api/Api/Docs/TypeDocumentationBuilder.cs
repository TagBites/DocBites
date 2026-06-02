using System.Collections.Generic;
using System.Linq;
using System.Text;
using TagBites.Reflection;
using TagBites.Text.Markdown;

namespace TagBites.Api.Docs
{
    public class TypeDocumentationBuilder
    {
        private bool HideInternalAccess { get; } = true;

        public CodeLanguage Language { get; set; } = CodeLanguageProvider.Default.Name;
        public IApiDocumentationReferenceResolver ApiReferenceResolver { get; set; }


        public void WriteTypeDoc(MarkdownDocument document, TypeModel type)
        {
            var section = document.AddSection(type.GetFriendlyName(Language));
            section.AddParagraph("Namespace: " + MarkdownText.Bold(type.GetFriendlyNamespace(true, Language)) + MarkdownText.LineBreak + "Assembly: " + MarkdownText.Bold(type.Assembly.Name));

            if (!string.IsNullOrEmpty(type.Summary))
                section.AddParagraph(MarkdownText.Raw(EscapeHtml(type.Summary)));
            section.AddCode(Language.ToString().ToLower(), type.GetFriendlySignature(MemberFriendlySignatureOptions.Full));

            if (!string.IsNullOrEmpty(type.Remarks))
                section.AddSection("Remarks").AddParagraph(MarkdownText.Raw(EscapeHtml(type.Remarks)));

            WriteMembers(section, "Constructors", type.GetConstructors().ToList());
            WriteMembers(section, "Fields", type.Fields);
            WriteMembers(section, "Properties", type.GetNamedProperties().ToList());
            WriteMembers(section, "Indexers", type.GetIndexers().ToList());
            WriteMembers(section, "Methods", type.GetNamedMethods().ToList());
            WriteMembers(section, "Events", type.Events);
        }
        private void WriteMembers<T>(MarkdownSection typeSection, string name, IList<T> members) where T : MemberModel
        {
            if (members.Count == 0)
                return;

            var membersSection = typeSection.AddSection(name);

            foreach (var member in members)
            {
                var section = membersSection.AddSection(member.GetFriendlyName()).SetCustomId(ApiDocumentationReferenceResolver.CorrectMemberUrlName(member.GetDocsSignatureString().Substring(2)));

                if (!string.IsNullOrEmpty(member.Summary))
                    section.AddParagraph(MarkdownText.Raw(EscapeHtml(member.Summary)));

                section.AddCode(Language.ToString().ToLower(), member.GetFriendlySignature(MemberFriendlySignatureOptions.WithoutNamespaces));

                if (!string.IsNullOrEmpty(member.Remarks))
                    section.AddSection("Remarks").AddParagraph(MarkdownText.Raw(EscapeHtml(member.Remarks)));

                var resultType = member is MethodModel { IsConstructor: true } ? null : member.ResultType;
                if (resultType is { Namespace: "System", Name: "Void" })
                    resultType = null;

                if (resultType != null)
                {
                    var typeLink = GetTypeLink(resultType);
                    if (!string.IsNullOrEmpty(typeLink))
                        section.AddParagraph(MarkdownText.Raw("Result Type: " + EscapeHtml(typeLink)));
                }

                if (member is MethodModel m)
                {
                    if (m.Parameters.Count > 0)
                    {
                        var table = section.AddSection("Parameters").AddTable().SetHeaders("Type", "Name");

                        foreach (var p in m.Parameters)
                        {
                            var typeLink = GetTypeLink(p.ParameterType);
                            table.WithRow(MarkdownText.Raw(EscapeHtml(typeLink)), p.Name, string.IsNullOrEmpty(p.Summary) ? MarkdownText.Empty : MarkdownText.Raw(EscapeHtml(p.Summary)));
                        }
                    }
                }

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

            var typeUrl = ApiReferenceResolver.GetUrl(type);
            var name = type.GetFriendlyName();

            var argumentIndex = name.IndexOf('<');
            if (argumentIndex > 0)
                name = name.Substring(0, argumentIndex);

            var link = string.IsNullOrEmpty(typeUrl)
                ? name
                : MarkdownText.Link(name, typeUrl).Markdown;

            if (type.Arguments.Count > 0)
            {
                var types = type.Arguments.Select(x => GetTypeLink(x));
                link = link + "<" + string.Join(",", types) + ">";
            }

            if (isNullable)
                link += "?";

            return link;
        }

        private static string EscapeHtml(string html) => html?.Replace("<", "&lt;").Replace(">", "&gt;");
    }
}
