using System.IO;
using System.Linq;
using TagBites.Reflection;
using Xunit;

namespace TagBites.Api.Tests
{
    public class MultiTargetTests
    {
        [Fact]
        public void TargetFrameworkFromMetadata()
        {
            Assert.Equal("net10.0", TargetFrameworkName.FromMetadata(".NETCoreApp,Version=v10.0"));
            Assert.Equal("netstandard2.0", TargetFrameworkName.FromMetadata(".NETStandard,Version=v2.0"));
            Assert.Equal("netcoreapp3.1", TargetFrameworkName.FromMetadata(".NETCoreApp,Version=v3.1"));
            Assert.Equal("net472", TargetFrameworkName.FromMetadata(".NETFramework,Version=v4.7.2"));
        }

        [Fact]
        public void MergedVariantsShareOneModel()
        {
            var assembly = LoadMergedTestAssembly();

            Assert.Equal(new[] { "net10.0", "netstandard2.0" }, assembly.Frameworks.OrderBy(x => x));
            Assert.Single(assembly.Types, x => x.Name == "TargetsClass");
        }

        [Fact]
        public void MembersInAllTargetsHaveNoFrameworks()
        {
            var type = LoadMergedTestAssembly().Types.First(x => x.Name == "TargetsClass");

            Assert.Null(type.Frameworks);
            Assert.Null(type.GetMembers().First(x => x.Name == "SharedMethod").Frameworks);
        }

        [Fact]
        public void MembersOfOneTargetKeepTheirFrameworks()
        {
            var assembly = LoadMergedTestAssembly();

            var modernMethod = assembly.Types.First(x => x.Name == "TargetsClass").GetMembers().First(x => x.Name == "ModernMethod");
            Assert.Equal(new[] { "net10.0" }, modernMethod.Frameworks);

            var modernType = assembly.Types.First(x => x.Name == "ModernOnlyClass");
            Assert.Equal(new[] { "net10.0" }, modernType.Frameworks);
        }

        [Fact]
        public void DocumentationOfEveryVariantIsLoaded()
        {
            var product = new ProductModel();
            product.Assemblies.Add(LoadMergedTestAssembly());
            product.LoadDocumentation(new ApiDocumentationReferenceResolver());

            var modernMethod = product.GetTypes().First(x => x.Name == "TargetsClass").GetMembers().First(x => x.Name == "ModernMethod");
            Assert.Equal("Available on the modern target only.", modernMethod.Summary);
        }

        private static AssemblyModel LoadMergedTestAssembly()
        {
            var current = TestAssemblyProvider.TestAssemblyFileName;
            var name = Path.GetFileName(current);

            var files = Directory.GetDirectories(Path.GetDirectoryName(current))
                .Select(x => Path.Combine(x, name))
                .Where(File.Exists)
                .Prepend(current)
                .ToList();

            Assert.Equal(2, files.Count);

            return AssemblyAnalyzer.LoadAssemblies(files).Single();
        }
    }
}
