using DocBites.Docs;
using DocBites.Reflection;
using DocBites.Tests.Assembly;
using TagBites.IO;
using TagBites.Text.Markdown;
using Xunit;

namespace DocBites.Tests
{
    public class DelegateTests
    {
        [Fact]
        public void DelegateIsNotAClass()
        {
            Assert.Equal(TypeKind.Delegate, GetType(typeof(FileTakenDelegate)).Kind);
            Assert.Equal(TypeKind.Class, GetType(typeof(FileReadEventArgs)).Kind);
        }

        [Fact]
        public void SignatureIsTheOneOfTheInvokeMethod()
        {
            var text = WriteType(typeof(FileTakenDelegate));

            Assert.Contains("public delegate bool FileTakenDelegate(string name, long size)", text);
            Assert.DoesNotContain("class", text);
            Assert.DoesNotContain("MulticastDelegate", text);
        }

        [Fact]
        public void ParametersAndResultAreDocumentedOnTheType()
        {
            var text = WriteType(typeof(FileTakenDelegate));

            Assert.Contains("## Parameters", text);
            Assert.Contains("The name of the file.", text);
            Assert.Contains("## Returns", text);
            Assert.Contains("The answer of the reader.", text);
        }

        [Fact]
        public void InvokeAndTheOtherCompilerMembersStayOut()
        {
            var text = WriteType(typeof(FileTakenDelegate));

            Assert.DoesNotContain("BeginInvoke", text);
            Assert.DoesNotContain("EndInvoke", text);
            Assert.DoesNotContain("## Methods", text);
            Assert.DoesNotContain("## Constructors", text);
        }

        [Fact]
        public void VoidDelegateHasNoResultSection()
        {
            var text = WriteType(typeof(FileReadDelegate));

            Assert.Contains("public delegate void FileReadDelegate(", text);
            Assert.DoesNotContain("## Returns", text);
        }

        [Fact]
        public void IndexKeepsDelegatesAndEventArgumentsTogether()
        {
            const string groupName = "| Delegates and event arguments";

            var index = WriteIndex();
            var group = index[index.IndexOf(groupName, StringComparison.Ordinal)..];

            Assert.Contains("FileTakenDelegate", group);
            Assert.Contains("FileReadDelegate", group);
            Assert.Contains("FileReadEventArgs", group);

            var classes = index[index.IndexOf("| Classes", StringComparison.Ordinal)..index.IndexOf(groupName, StringComparison.Ordinal)];
            Assert.DoesNotContain("EventArgs", classes);
        }

        private static TypeModel GetType(Type type) => LoadAssembly().Types.First(x => x.Name == type.Name);
        private static AssemblyModel LoadAssembly()
        {
            var assembly = new AssemblyAnalyzer().Analyze(TestAssemblyProvider.TestAssemblyFileName);

            var documentation = new AssemblyDocumentation();
            documentation.Load(Path.ChangeExtension(TestAssemblyProvider.TestAssemblyFileName, ".xml"));
            assembly.LoadDocumentation(documentation);

            return assembly;
        }

        private static string WriteType(Type type)
        {
            var assembly = LoadAssembly();
            var resolver = new ApiDocumentationReferenceResolver();
            resolver.AddAssembly(assembly, string.Empty);

            var document = new MarkdownDocument();
            new TypeDocumentationBuilder { ApiReferenceResolver = resolver }.WriteTypeDoc(document, assembly.Types.First(x => x.Name == type.Name));

            return document.ToString().Replace("\r\n", "\n");
        }
        private static string WriteIndex()
        {
            var product = new ProductModel();
            product.Assemblies.Add(LoadAssembly());

            var resolver = new ApiDocumentationReferenceResolver();
            resolver.AddAssembly(product.Assemblies[0], string.Empty);

            var directory = FileSystem.Local.GetDirectory(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()));
            directory.Create();

            try
            {
                new DocumentationBuilder(product, resolver).BuildDocumentation(directory);
                return File.ReadAllText(Path.Combine(directory.FullName, "index.md"));
            }
            finally
            {
                Directory.Delete(directory.FullName, true);
            }
        }
    }
}
