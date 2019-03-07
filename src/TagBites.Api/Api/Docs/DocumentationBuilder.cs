using System.Collections.Generic;
using System.IO;
using System.Linq;
using TagBites.Markdown;
using TagBites.Reflection;
using static TagBites.Markdown.MarkdownSyntax;

namespace TagBites.Api.Docs
{
    public class DocumentationBuilder
    {
        private bool HideInternalAccess { get; } = true;
        public CodeLanguage Language { get; set; } = CodeLanguageProvider.Default.Name;


        public void CreateAssemblyDocs(MarkdownDocument document, AssemblyModel assembly)
        {
            foreach (var type in assembly.Types)
            {
                document.AddHeader(1, type.GetFriendlyName(Language));
                document.AddParagraph($"Namespace: {Bold(type.GetFriendlyNamespace(true, Language))}  \nAssembly: {Bold(type.Assembly.Name)} ");

                if (!string.IsNullOrEmpty(type.Summary))
                    document.AddParagraph(type.Summary);
                document.AddCode(Language.ToString().ToLower(), type.GetFriendlySignature(MemberFriendlySignatureOptions.Full));

                WriteMembers(document, "Events", type, type.Events);
                WriteMembers(document, "Fields", type, type.Fields);
                WriteMembers(document, "Indexers", type, type.GetIndexers().ToList());
                WriteMembers(document, "Properties", type, type.GetNamedProperties().ToList());
                WriteMembers(document, "Constructors", type, type.GetConstructors().ToList());
                WriteMembers(document, "Methods", type, type.GetNamedMethods().ToList());
            }

            var text = document.ToString();
            File.WriteAllText(@"C:\Users\User\Desktop\docs.md", text);
        }

        private void WriteMembers<T>(MarkdownDocument document, string name, TypeModel type, IList<T> members) where T : MemberModel
        {
            if (members.Count == 0)
                return;

            document.WithHeader(2, name);

            var table = document.AddTable();

            foreach (var member in members)
            {
                // Marks
                var marks = " ";
                if (((member as MethodModel)?.IsStatic ?? (member as PropertyModel)?.IsStatic ?? (member as EventModel)?.IsStatic) == true)
                    marks += Bold("s") + " ";
                var access = member.Access;
                if (access == MemberAccess.Protected || access == MemberAccess.ProtectedInternal)
                    marks += Bold("p") + " ";
                if (((member as MethodModel)?.CanOverride ?? (member as PropertyModel)?.CanOverride ?? (member as EventModel)?.CanOverride) == true)
                    marks += Bold("v") + " ";

                // Return type
                var returnType = member is MethodModel m && m.IsConstructor
                    ? null
                    : EscapeHtml(member.GetResultFriendlyName(FriendlyNameOptions.Normal, Language));
                var memberName = EscapeHtml(member.GetFriendlySignature(MemberFriendlySignatureOptions.Name, Language));

                // Row
                if (returnType != null)
                    table.WithRow(marks, returnType, memberName, member.Summary);
                else
                    table.WithRow(marks, memberName, member.Summary);
            }
        }
    }
}
