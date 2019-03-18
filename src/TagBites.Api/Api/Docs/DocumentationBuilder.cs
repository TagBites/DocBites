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


        public void WriteTypeDoc(MarkdownDocument document, TypeModel type)
        {
            document.AddHeader(1, type.GetFriendlyName(Language));
            document.AddParagraph($"Namespace: {Bold(type.GetFriendlyNamespace(true, Language))}  \nAssembly: {Bold(type.Assembly.Name)} ");

            if (!string.IsNullOrEmpty(type.Summary))
                document.AddParagraph(type.Summary);
            document.AddCode(Language.ToString().ToLower(), type.GetFriendlySignature(MemberFriendlySignatureOptions.Full));

            WriteMembers(document, "Constructors", type.GetConstructors().ToList());
            WriteMembers(document, "Fields", type.Fields);
            WriteMembers(document, "Properties", type.GetNamedProperties().ToList());
            WriteMembers(document, "Indexers", type.GetIndexers().ToList());
            WriteMembers(document, "Methods", type.GetNamedMethods().ToList());
            WriteMembers(document, "Events", type.Events);
        }
        private void WriteMembers<T>(MarkdownDocument document, string name, IList<T> members) where T : MemberModel
        {
            if (members.Count == 0)
                return;

            document.WithHeader(2, name);

            //var table = document.AddTable();

            foreach (var member in members)
            {
                document.WithHeader(3, member.GetFriendlyName(), DocumentationReferenceResolver.CorrectMemberUrlName(member.GetDocsSignatureString().Substring(2)));

                if (!string.IsNullOrEmpty(member.Summary))
                    document.AddParagraph(member.Summary);

                document.AddCode(Language.ToString().ToLower(), member.GetFriendlySignature(MemberFriendlySignatureOptions.WithoutNamespaces));

                if (member is MethodModel m)
                {
                    //if (m.GenericParameters.Count > 0)
                    //{
                    //    document.WithHeader(4, "Generic Parameters");

                    //    var table = document.AddTable().WithHeaders("Type");

                    //    foreach (var p in m.GenericParameters)
                    //        table.WithRow(p.Name);
                    //}

                    if (m.Parameters.Count > 0)
                    {
                        document.WithHeader(4, "Parameters");

                        var table = document.AddTable().WithHeaders("Type", "Name");

                        foreach (var p in m.Parameters)
                            table.WithRow(p.ParameterType.GetFriendlyName(), p.Name, p.Summary);
                    }
                }

                //// Marks
                //var marks = " ";
                //if (((member as MethodModel)?.IsStatic ?? (member as PropertyModel)?.IsStatic ?? (member as EventModel)?.IsStatic) == true)
                //    marks += Bold("s") + " ";
                //var access = member.Access;
                //if (access == MemberAccess.Protected || access == MemberAccess.ProtectedInternal)
                //    marks += Bold("p") + " ";
                //if (((member as MethodModel)?.CanOverride ?? (member as PropertyModel)?.CanOverride ?? (member as EventModel)?.CanOverride) == true)
                //    marks += Bold("v") + " ";

                //// Return type
                //var returnType = member is MethodModel m && m.IsConstructor
                //    ? null
                //    : EscapeHtml(member.GetResultFriendlyName(FriendlyNameOptions.Normal, Language));
                //var memberName = EscapeHtml(member.GetFriendlySignature(MemberFriendlySignatureOptions.Name, Language));

                //// Row
                //if (returnType != null)
                //    table.WithRow(marks, returnType, memberName, member.Summary);
                //else
                //    table.WithRow(marks, memberName, member.Summary);
            }
        }
    }
}
