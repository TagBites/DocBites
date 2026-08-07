using DocBites.Docs;
using DocBites.Reflection;
using DocBites.Tests.Assembly;
using TagBites.Text.Markdown;
using Xunit;

namespace DocBites.Tests
{
    public class TypeSelectionTests
    {
        [Theory]
        [InlineData("TagBites.IO.FileHash", true)]
        [InlineData("TagBites.IO.FileHashAlgorithm", false)]
        [InlineData("TagBites.IO.Operations.IFileSystemReadOperations", true)]
        [InlineData("TagBites.IO.Operations", true)]
        [InlineData("TagBites.IO.OperationsHelper", false)]
        [InlineData("TagBites.IO.FileLink", false)]
        public void NameAndNamespaceMatch(string fullTypeName, bool matches)
        {
            var patterns = new TypeNamePatterns("TagBites.IO.Operations; TagBites.IO.FileHash");
            Assert.Equal(matches, patterns.Matches(fullTypeName));
        }

        [Theory]
        [InlineData("TagBites.IO.PathUtils", true)]
        [InlineData("TagBites.IO.Internal.Buffer", true)]
        [InlineData("TagBites.IO.InternalBuffer", false)]
        [InlineData("TagBites.IO.FileSystemBase", true)]
        [InlineData("TagBites.IO.BaseFileSystem", false)]
        [InlineData("TagBites.Internal.Reader", true)]
        [InlineData("TagBites.IO.FileLink", false)]
        public void PatternMatchesTheFullName(string fullTypeName, bool matches)
        {
            var patterns = new TypeNamePatterns("*Utils,*.Internal.*,*Base");
            Assert.Equal(matches, patterns.Matches(fullTypeName));
        }

        [Fact]
        public void EmptyPatternsMatchNothing()
        {
            var patterns = new TypeNamePatterns(null);

            Assert.True(patterns.IsEmpty);
            Assert.False(patterns.Matches("TagBites.IO.FileHash"));
        }

        [Fact]
        public void ExcludedTypeIsReferencedWithoutLink()
        {
            Assert.Contains("](docbites.tests.assembly.inheritdocbase", WriteType(null, null));

            var text = WriteType(null, "DocBites.Tests.Assembly.InheritDocBase");

            Assert.Contains("InheritDocBase", text);
            Assert.DoesNotContain("](docbites.tests.assembly.inheritdocbase", text);
        }

        [Fact]
        public void TypeOutsideTheIncludedOnesIsReferencedWithoutLink()
        {
            var text = WriteType("DocBites.Tests.Assembly.InheritDocClass", null);

            Assert.Contains("InheritDocBase", text);
            Assert.DoesNotContain("](docbites.tests.assembly.inheritdocbase", text);
        }

        [Fact]
        public void ExclusionWinsOverInclusion()
        {
            var text = WriteType("DocBites.Tests.Assembly", "DocBites.Tests.Assembly.InheritDocBase");

            Assert.Contains("InheritDocBase", text);
            Assert.DoesNotContain("](docbites.tests.assembly.inheritdocbase", text);
        }

        private static string WriteType(string included, string excluded)
        {
            var type = TestAssemblyProvider.GetType(typeof(InheritDocClass));
            var resolver = new ApiDocumentationReferenceResolver();
            resolver.AddAssembly(TestAssemblyProvider.TestAssembly, string.Empty);

            var product = new ProductModel();
            product.Assemblies.Add(TestAssemblyProvider.TestAssembly);

            var builder = new DocumentationBuilder(product, resolver)
            {
                IncludeTypes = new TypeNamePatterns(included),
                ExcludeTypes = new TypeNamePatterns(excluded)
            };
            resolver.IsDocumented = builder.IsDocumented;

            var document = new MarkdownDocument();
            new TypeDocumentationBuilder { ApiReferenceResolver = resolver }.WriteTypeDoc(document, type);

            return document.ToString().Replace("\r\n", "\n");
        }
    }
}
