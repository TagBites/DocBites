using DocBites.Nuget;
using TagBites.IO.Zip;
using Xunit;

namespace DocBites.Tests
{
    public class NugetSourceTests
    {
        [Theory]
        [InlineData("TagBites.IO", "TagBites.IO", null)]
        [InlineData("TagBites.IO@1.3.13", "TagBites.IO", "1.3.13")]
        [InlineData("TagBites.IO@1.4.0-preview.0.2", "TagBites.IO", "1.4.0-preview.0.2")]
        [InlineData("TagBites.IO@", "TagBites.IO@", null)]
        [InlineData("@1.3.13", "@1.3.13", null)]
        public void SourceSplitsIntoIdAndVersion(string source, string id, string version)
        {
            var parsed = NugetFeed.ParseSource(source);

            Assert.Equal(id, parsed.Id);
            Assert.Equal(version, parsed.Version);
        }

        [Fact]
        public void LibrariesComeFromEveryTargetDirectory()
        {
            var fileName = CreatePackage(
                "lib/net8.0/Sample.dll",
                "lib/net8.0/Sample.xml",
                "lib/netstandard2.0/Sample.dll",
                "content/readme.txt");

            using var package = new NugetPackage("Sample", "1.0.0", fileName);

            Assert.Equal(
                ["/lib/net8.0/Sample.dll", "/lib/netstandard2.0/Sample.dll"],
                package.GetLibraries().Select(x => x.FullName));
        }

        [Fact]
        public void PackageWithoutLibrariesIsReported()
        {
            var fileName = CreatePackage("content/readme.txt");

            using var package = new NugetPackage("Sample", "1.0.0", fileName);
            var exception = Assert.Throws<NugetPackageException>(() => package.GetLibraries());

            Assert.Equal(NugetPackageErrorType.NoAssemblies, exception.ErrorType);
        }

        [Theory]
        [InlineData("TagBites.IO.1.3.13.nupkg", "TagBites.IO", "1.3.13")]
        [InlineData("TagBites.IO.Zip.1.2.3-preview.0.6.nupkg", "TagBites.IO.Zip", "1.2.3-preview.0.6")]
        [InlineData("Sample.nupkg", "Sample", null)]
        public void OpenReadsIdAndVersionFromTheFileName(string fileName, string id, string version)
        {
            var path = Path.Combine(Path.GetTempPath(), fileName);
            File.Copy(CreatePackage("lib/net8.0/Sample.dll"), path, true);

            using (var package = NugetPackage.Open(path))
            {
                Assert.Equal(id, package.Id);
                Assert.Equal(version, package.Version);
            }

            Assert.True(File.Exists(path));
            File.Delete(path);
        }

        [Fact]
        public void ArchiveIsRemovedWithThePackage()
        {
            var fileName = CreatePackage("lib/net8.0/Sample.dll");

            using (new NugetPackage("Sample", "1.0.0", fileName))
                Assert.True(File.Exists(fileName));

            Assert.False(File.Exists(fileName));
        }

        private static string CreatePackage(params string[] entries)
        {
            var fileName = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + ".nupkg");

            using (var archive = ZipFileSystem.Create(fileName))
                foreach (var entry in entries)
                    using (var stream = archive.GetFile(entry).OpenWrite())
                        stream.WriteByte(0);

            return fileName;
        }
    }
}
