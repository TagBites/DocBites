using System.Linq;
using System.Xml.Linq;
using TagBites.Reflection;
using Xunit;

namespace TagBites.Api.Tests
{
    public class AssemblyDocumentationTests
    {
        [Fact]
        public void ParamrefTag()
        {
            var member = LoadMember(@"<member name=""M:Markdown.Table.SetHeaders(System.String[])""><summary>Replaces all column headers with <paramref name=""columns""/>.</summary></member>");
            Assert.Equal("Replaces all column headers with `columns`.", member.Summary);
        }

        [Fact]
        public void TypeParamrefTag()
        {
            var member = LoadMember(@"<member name=""M:Markdown.Element.Add``1(``0)""><summary>Adds the given <typeparamref name=""TElement""/> to the document.</summary></member>");
            Assert.Equal("Adds the given `TElement` to the document.", member.Summary);
        }

        [Fact]
        public void InlineCodeTag()
        {
            var member = LoadMember(@"<member name=""T:Markdown.Table""><summary>A table with a header row, written with the <c>|</c> marker.</summary></member>");
            Assert.Equal("A table with a header row, written with the `|` marker.", member.Summary);
        }

        [Fact]
        public void CodeBlockTag()
        {
            var member = LoadMember(@"<member name=""T:Markdown.Sample""><summary>Example.</summary><remarks>Usage:<code>
    var quote = new MarkdownQuote(""cited"");
    quote.AddCode(""csharp"", ""var x = 1;"");
    </code>End.</remarks></member>");

            Assert.Equal("Usage:\n```csharp\nvar quote = new MarkdownQuote(\"cited\");\nquote.AddCode(\"csharp\", \"var x = 1;\");\n```\nEnd.", member.Remarks);
        }

        [Fact]
        public void LineBreakTags()
        {
            var member = LoadMember(@"<member name=""P:Markdown.Format.Kind""><summary>Kind.</summary><remarks>The first line.<br/>The second line.<para/>A new paragraph.</remarks></member>");
            Assert.Equal("The first line.  \nThe second line.\n\nA new paragraph.", member.Remarks);
        }

        [Fact]
        public void GenericParameterNamesFromRuntime()
        {
            var resolver = new ApiDocumentationReferenceResolver();
            AssemblyDocumentationMemberSignature.TryParse("T:System.Collections.Generic.Dictionary`2", out var reference);

            Assert.Equal("[Dictionary<TKey, TValue>](https://docs.microsoft.com/dotnet/api/System.Collections.Generic.Dictionary-2 \"System.Collections.Generic.Dictionary<TKey,TValue>\")", resolver.Resolve(null, reference, true, true));
        }

        [Fact]
        public void XmlEntities()
        {
            var member = LoadMember(@"<member name=""T:Markdown.Quote""><summary>A quote, written with the <c>&gt;</c> marker, separated by &amp;.</summary></member>");
            Assert.Equal("A quote, written with the `>` marker, separated by &.", member.Summary);
        }

        [Fact]
        public void RemarksInlineTags()
        {
            var member = LoadMember(@"<member name=""M:Markdown.Table.SetHeaders(System.String[])""><summary>Replaces headers.</summary><remarks>A header escapes the <c>|</c> character, <paramref name=""columns""/> sets the count.</remarks></member>");
            Assert.Equal("A header escapes the `|` character, `columns` sets the count.", member.Remarks);
        }

        [Fact]
        public void ExceptionTag()
        {
            var member = LoadMember(@"<member name=""M:Markdown.Format.MakeReadOnly""><summary>Locks the format.</summary><exception cref=""T:System.InvalidOperationException"">The format is already in <c>use</c>.</exception></member>");
            var exception = member.Exceptions.Single();

            Assert.Equal("`System.InvalidOperationException`", exception.Type);
            Assert.Equal("The format is already in `use`.", exception.Description);
        }

        [Fact]
        public void TypeParamTag()
        {
            var member = LoadMember(@"<member name=""M:Markdown.Element.Add``1(``0)""><summary>Adds an element.</summary><typeparam name=""TElement"">The type of the added element.</typeparam></member>");
            var typeParameter = member.TypeParameters.Single();

            Assert.Equal("TElement", typeParameter.Name);
            Assert.Equal("The type of the added element.", typeParameter.Description);
        }

        [Fact]
        public void MinimalInvokableNames()
        {
            AssemblyDocumentationMemberSignature.TryParse("M:Markdown.Content.Element.AddSection(Markdown.Content.Text)", out var method);
            AssemblyDocumentationMemberSignature.TryParse("P:Markdown.Content.Element.Header", out var sameType);
            AssemblyDocumentationMemberSignature.TryParse("T:Markdown.Content.Document", out var sameNamespace);
            AssemblyDocumentationMemberSignature.TryParse("T:Markdown.Other.Document", out var otherNamespace);

            Assert.Equal("AddSection(Text)", method.GetMinimalInvokable(sameType));
            Assert.Equal("Element.AddSection(Text)", method.GetMinimalInvokable(sameNamespace));
            Assert.Equal("Element.AddSection(Text)", method.GetMinimalInvokable(otherNamespace));
        }

        [Fact]
        public void ShortParameterTypes()
        {
            AssemblyDocumentationMemberSignature.TryParse("M:Markdown.Content.Options.Fork(System.Type,System.Collections.Generic.IList{System.ValueTuple{System.Type,System.String}},System.Nullable{System.Boolean})", out var method);
            AssemblyDocumentationMemberSignature.TryParse("T:Markdown.Content.Options", out var context);

            Assert.Equal("Fork(Type,IList<(Type,string)>,bool?)", method.GetMinimalInvokable(context));
        }

        private static AssemblyDocumentationMember LoadMember(string memberXml)
        {
            var documentation = new AssemblyDocumentation();
            documentation.Load(XDocument.Parse($"<doc><assembly><name>Markdown</name></assembly><members>{memberXml}</members></doc>"));
            return documentation.Members.Single();
        }
    }
}
