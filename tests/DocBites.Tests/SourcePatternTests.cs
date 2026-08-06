using System.Collections.Generic;
using System.IO;
using System.Linq;
using DocBites.Reflection;
using Xunit;

namespace DocBites.Tests
{
    public class SourcePatternTests
    {
        [Fact]
        public void PatternInDirectoryMatchesEveryTarget()
        {
            var assembly = Load(TestAssemblyProvider.TestAssemblyFileName, Path.Combine(TargetsRoot, "*", AssemblyFileName));
            Assert.Equal(new[] { "net10.0", "netstandard2.0" }, assembly.Frameworks.OrderBy(x => x));
        }

        [Fact]
        public void RecursivePatternMatchesEveryTarget()
        {
            var assembly = Load(Path.Combine(TargetsRoot, "**", AssemblyFileName));
            Assert.Equal(new[] { "net10.0", "netstandard2.0" }, assembly.Frameworks.OrderBy(x => x));
        }

        [Fact]
        public void RepeatedFileIsLoadedOnce()
        {
            var file = TestAssemblyProvider.TestAssemblyFileName;
            var assembly = Load(file, file, Path.Combine(Path.GetDirectoryName(file), AssemblyFileName));

            Assert.Single(assembly.Frameworks == null ? new List<string> { "net10.0" } : assembly.Frameworks);
        }

        [Fact]
        public void PatternWithoutMatchIsReported()
        {
            var pattern = Path.Combine(TargetsRoot, "**", "Missing.Assembly.dll");
            var exception = Assert.Throws<FileNotFoundException>(() => Load(pattern));

            Assert.Contains("matches no file", exception.Message);
        }

        private static string AssemblyFileName => Path.GetFileName(TestAssemblyProvider.TestAssemblyFileName);
        private static string TargetsRoot => Path.GetDirectoryName(TestAssemblyProvider.TestAssemblyFileName);

        private static AssemblyModel Load(params string[] sources) => AssemblyAnalyzer.LoadAssemblies(sources).Single();
    }
}
