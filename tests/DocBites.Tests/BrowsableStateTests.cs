using System.ComponentModel;
using DocBites.Docs;
using DocBites.Reflection;
using DocBites.Tests.Assembly;
using TagBites.Text.Markdown;
using Xunit;

namespace DocBites.Tests
{
    public class BrowsableStateTests
    {
        [Fact]
        public void StateFromAttribute()
        {
            var type = TestAssemblyProvider.GetType(typeof(BrowsableClass));

            Assert.Equal(EditorBrowsableState.Never, TestAssemblyProvider.GetType(typeof(HiddenClass)).Browsable);
            Assert.Equal(EditorBrowsableState.Always, type.Browsable);
            Assert.Equal(EditorBrowsableState.Always, GetProperty(type, nameof(BrowsableClass.Size)).Browsable);
            Assert.Equal(EditorBrowsableState.Advanced, GetProperty(type, nameof(BrowsableClass.Capacity)).Browsable);
            Assert.Equal(EditorBrowsableState.Never, GetProperty(type, nameof(BrowsableClass.Offset)).Browsable);
        }

        [Fact]
        public void HiddenMemberIsSkipped()
        {
            var text = WriteType(typeof(BrowsableClass), false);

            Assert.Contains("### <a id=\"docbites-tests-assembly-browsableclass-size\"></a> Size", text);
            Assert.DoesNotContain("Offset", text);
        }

        [Fact]
        public void HiddenMemberCarriesBadge()
        {
            var text = WriteType(typeof(BrowsableClass), true);

            Assert.Contains("### <a id=\"docbites-tests-assembly-browsableclass-offset\"></a> Offset\n\n**Hidden**", text);
        }

        [Fact]
        public void AdvancedMemberCarriesBadge()
        {
            var text = WriteType(typeof(BrowsableClass), false);
            Assert.Contains("### <a id=\"docbites-tests-assembly-browsableclass-capacity\"></a> Capacity\n\n**Advanced**", text);
        }

        [Fact]
        public void HiddenTypeIsReferencedWithoutLink()
        {
            Assert.Contains("[HiddenClass](", WriteType(typeof(BrowsableClass), true));

            var text = WriteType(typeof(BrowsableClass), false);

            Assert.Contains("HiddenClass", text);
            Assert.DoesNotContain("[HiddenClass](", text);
        }

        private static PropertyModel GetProperty(TypeModel type, string name) => type.Properties.Single(x => x.Name == name);
        private static string WriteType(Type type, bool includeHidden)
        {
            var resolver = new ApiDocumentationReferenceResolver();
            resolver.AddAssembly(TestAssemblyProvider.TestAssembly, string.Empty);

            var builder = new TypeDocumentationBuilder
            {
                ApiReferenceResolver = resolver,
                IncludeHidden = includeHidden
            };
            resolver.IsDocumented = builder.IsDocumented;

            var document = new MarkdownDocument();
            builder.WriteTypeDoc(document, TestAssemblyProvider.GetType(type));
            return document.ToString().Replace("\r\n", "\n");
        }
    }
}
