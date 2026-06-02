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

        private static AssemblyDocumentationMember LoadMember(string memberXml)
        {
            var documentation = new AssemblyDocumentation();
            documentation.Load(XDocument.Parse($"<doc><assembly><name>Markdown</name></assembly><members>{memberXml}</members></doc>"));
            return documentation.Members.Single();
        }
    }
}
