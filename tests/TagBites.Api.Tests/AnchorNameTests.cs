using TagBites.Reflection;
using Xunit;

namespace TagBites.Api.Tests
{
    public class AnchorNameTests
    {
        [Theory]
        [InlineData("System.String.LastIndexOf(System.String,System.Int32,System.Int32)", "system-string-lastindexof(system-string-system-int32-system-int32)")]
        [InlineData("System.Collections.Generic.List`1.Add(`0)", "system-collections-generic-list-1-add(-0)")]
        [InlineData("System.Collections.Generic.List`1.AddRange(System.Collections.Generic.IEnumerable{`0})", "system-collections-generic-list-1-addrange(system-collections-generic-ienumerable((-0)))")]
        [InlineData("System.Collections.Generic.List`1.CopyTo(`0[])", "system-collections-generic-list-1-copyto(-0())")]
        [InlineData("System.Collections.Generic.List`1.CopyTo(System.Int32,`0[],System.Int32,System.Int32)", "system-collections-generic-list-1-copyto(system-int32-0()-system-int32-system-int32)")]
        [InlineData("System.Collections.Generic.List`1.ConvertAll``1(System.Converter{`0,``0})", "system-collections-generic-list-1-convertall-1(system-converter((-0-0)))")]
        [InlineData("System.Int32.TryParse(System.String,System.Int32@)", "system-int32-tryparse(system-string-system-int32@)")]
        [InlineData("TagBites.Text.Markdown.MarkdownText.Empty", "tagbites-text-markdown-markdowntext-empty")]
        public void AnchorFollowsDocsFormat(string signature, string expected)
        {
            Assert.Equal(expected, ApiDocumentationReferenceResolver.GetAnchorName(signature));
        }

        [Theory]
        [InlineData("M:TagBites.Text.Markdown.MarkdownContentElement.AddCode(System.String,System.String)", "tagbites-text-markdown-markdowncontentelement-addcode(system-string-system-string)")]
        [InlineData("M:TagBites.Text.Markdown.MarkdownContentElement.AddCore``1(``0)", "tagbites-text-markdown-markdowncontentelement-addcore-1(-0)")]
        [InlineData("P:TagBites.Text.Markdown.MarkdownText.Empty", "tagbites-text-markdown-markdowntext-empty")]
        [InlineData("M:TagBites.Text.Markdown.MarkdownText.op_Implicit(System.String)~TagBites.Text.Markdown.MarkdownText", "tagbites-text-markdown-markdowntext-op-implicit(system-string)-tagbites-text-markdown-markdowntext")]
        public void MemberAnchorRepeatsFullName(string signature, string expected)
        {
            AssemblyDocumentationMemberSignature.TryParse(signature, out var reference);
            Assert.Equal(expected, ApiDocumentationReferenceResolver.GetMemberAnchorName(reference));
        }
    }
}
