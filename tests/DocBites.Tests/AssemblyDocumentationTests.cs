using System.Linq;
using System.Xml.Linq;
using DocBites.Reflection;
using Xunit;

namespace DocBites.Tests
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
        public void LangwordAndHrefTags()
        {
            var member = LoadMember(@"<member name=""M:Markdown.Text.Raw(System.String)""><summary>Returns <see langword=""null""/> for an empty text, see <see href=""https://commonmark.org"">CommonMark</see>.</summary></member>");
            Assert.Equal("Returns `null` for an empty text, see [CommonMark](https://commonmark.org).", member.Summary);
        }

        [Fact]
        public void ListTag()
        {
            var member = LoadMember(@"<member name=""T:Markdown.Format""><summary>Kinds.</summary><remarks>Supported:<list type=""bullet""><item><description>Markdown</description></item><item><term>Plain</term><description>text only</description></item></list>End.</remarks></member>");
            Assert.Equal("Supported:\n\n- Markdown\n- **Plain** - text only\n\nEnd.", member.Remarks);
        }

        [Fact]
        public void UnknownTagKeepsItsText()
        {
            var member = LoadMember(@"<member name=""M:Markdown.Text.Write""><summary>The value of the <cref name=""Task{TResult}"" /> parameter contains <note>the result</note>.</summary></member>");
            Assert.Equal("The value of the  parameter contains the result.", member.Summary);
        }

        [Fact]
        public void ReturnsNestedInSummary()
        {
            var member = LoadMember(@"<member name=""P:Markdown.Table.Caption""><summary>Gets the caption.<returns>A <see cref=""T:System.String""/> holding the caption.</returns></summary></member>");

            Assert.Equal("Gets the caption.", member.Summary);
            Assert.Equal("A `System.String` holding the caption.", member.Returns);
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

        [Fact]
        public void ReturnsAndExampleTags()
        {
            var member = LoadMember(@"<member name=""M:Markdown.Text.Link(System.String)""><summary>Builds a link.</summary><returns>The link, or <c>null</c> when the address is empty.</returns><example>MarkdownText.Link(""https://tagbites.com"");</example></member>");

            Assert.Equal("The link, or `null` when the address is empty.", member.Returns);
            Assert.Equal(@"MarkdownText.Link(""https://tagbites.com"");", member.Examples);
        }

        [Fact]
        public void ValueTagOfProperty()
        {
            var member = LoadMember(@"<member name=""P:Markdown.Table.Rows""><summary>The rows.</summary><value>The rows of the table.</value></member>");
            Assert.Equal("The rows of the table.", member.Returns);
        }

        [Fact]
        public void InheritDocFromReference()
        {
            var documentation = Load(
                @"<member name=""M:Markdown.Text.Link(Markdown.Target)""><summary>Builds a link to the target.</summary><remarks>The address is the anchor.</remarks><exception cref=""T:System.ArgumentException"">The target carries no anchor.</exception></member>"
                + @"<member name=""M:Markdown.Text.Link(Markdown.Text,Markdown.Target)""><summary>Builds a link with the given text.</summary><inheritdoc cref=""M:Markdown.Text.Link(Markdown.Target)""/></member>");

            var member = documentation.GetMember("M:Markdown.Text.Link(Markdown.Text,Markdown.Target)");

            Assert.Equal("Builds a link with the given text.", member.Summary);
            Assert.Equal("The address is the anchor.", member.Remarks);
            Assert.Equal("The target carries no anchor.", member.Exceptions.Single().Description);
        }

        [Fact]
        public void InheritDocFromBaseType()
        {
            var assembly = new AssemblyAnalyzer().Analyze(TestAssemblyProvider.TestAssemblyFileName);

            var documentation = new AssemblyDocumentation();
            documentation.Load(System.IO.Path.ChangeExtension(TestAssemblyProvider.TestAssemblyFileName, ".xml"));
            assembly.LoadDocumentation(documentation);

            var type = assembly.Types.First(x => x.Name == "InheritDocClass");
            var method = type.GetMembers().First(x => x.Name == "Write");

            Assert.Equal("The base of the inherit documentation example.", type.Summary);
            Assert.Equal("Writes the given value.", method.Summary);
            Assert.Equal("The base does nothing with it.", method.Remarks);
            Assert.Equal("The value to write.", ((MethodModel)method).Parameters.Single().Summary);
        }

        private static AssemblyDocumentationMember LoadMember(string memberXml) => Load(memberXml).Members.Single();
        private static AssemblyDocumentation Load(string membersXml)
        {
            var documentation = new AssemblyDocumentation();
            documentation.Load(XDocument.Parse($"<doc><assembly><name>Markdown</name></assembly><members>{membersXml}</members></doc>"));
            return documentation;
        }
    }
}
