using DocBites.Reflection;
using Xunit;

namespace DocBites.Tests
{
    public class ExternalLinkTests
    {
        [Theory]
        [InlineData("T:System.String")]
        [InlineData("T:Microsoft.Extensions.Logging.ILogger")]
        public void FrameworkTypeLinksToTheDefaultRoot(string signature)
        {
            Assert.Contains("(https://docs.microsoft.com/dotnet/api/", Resolve(signature));
        }

        [Theory]
        [InlineData("T:Serilog.LoggerConfiguration", "LoggerConfiguration")]
        [InlineData("T:Newtonsoft.Json.JsonConvert", "JsonConvert")]
        public void TypeOfAnotherProductKeepsItsNameOnly(string signature, string name)
        {
            Assert.Equal(name, Resolve(signature));
        }

        [Fact]
        public void NamespaceOfAnExternalProductLinksToItsRoot()
        {
            var resolver = new ApiDocumentationReferenceResolver();
            resolver.AddExternalDocumentation("TagBites", "https://tagbites.com/api/");

            Assert.Equal(
                "[ExpressionParser](https://tagbites.com/api/tagbites.expressions.expressionparser \"TagBites.Expressions.ExpressionParser\")",
                Resolve("T:TagBites.Expressions.ExpressionParser", resolver));
        }

        [Fact]
        public void LongestNamespaceWins()
        {
            var resolver = new ApiDocumentationReferenceResolver();
            resolver.AddExternalDocumentation("TagBites", "https://tagbites.com/api/");
            resolver.AddExternalDocumentation("TagBites.Expressions", "https://example.com/expressions/");

            Assert.Contains("(https://example.com/expressions/", Resolve("T:TagBites.Expressions.ExpressionParser", resolver));
            Assert.Contains("(https://tagbites.com/api/", Resolve("T:TagBites.IO.FileLink", resolver));
        }

        [Fact]
        public void NamespaceOutsideTheGivenOnesKeepsItsNameOnly()
        {
            var resolver = new ApiDocumentationReferenceResolver();
            resolver.AddExternalDocumentation("TagBites", "https://tagbites.com/api/");

            Assert.Equal("JsonConvert", Resolve("T:Newtonsoft.Json.JsonConvert", resolver));
            Assert.Equal("Reader", Resolve("T:TagBitesLike.Reader", resolver));
        }

        [Fact]
        public void ExternalRootWinsOverTheDefaultOne()
        {
            var resolver = new ApiDocumentationReferenceResolver();
            resolver.AddExternalDocumentation("Microsoft.Extensions", "https://example.com/extensions/");

            Assert.Contains("(https://example.com/extensions/", Resolve("T:Microsoft.Extensions.Logging.ILogger", resolver));
        }

        [Fact]
        public void MemberOfAnExternalTypeKeepsItsAnchor()
        {
            var resolver = new ApiDocumentationReferenceResolver();
            resolver.AddExternalDocumentation("TagBites", "https://tagbites.com/api/");

            Assert.Contains(
                "https://tagbites.com/api/tagbites.io.filelink#tagbites-io-filelink-contentpath",
                Resolve("P:TagBites.IO.FileLink.ContentPath", resolver));
        }

        private static string Resolve(string signature, ApiDocumentationReferenceResolver resolver = null)
        {
            AssemblyDocumentationMemberSignature.TryParse(signature, out var reference);
            return (resolver ?? new ApiDocumentationReferenceResolver()).Resolve(null, reference, true, true);
        }
    }
}
