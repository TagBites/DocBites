using System.Diagnostics;
using DocBites.Nuget;

namespace DocBites.Demo
{
    public class DocumentationGenerator
    {
        private const string OutputDirectory = "/documentation";

        public async Task<Documentation> GenerateAsync(string source, CancellationToken token = default)
        {
            var (id, version) = NugetFeed.ParseSource(source.Trim());
            if (string.IsNullOrEmpty(id))
                throw new NugetPackageException(NugetPackageErrorType.PackageNotFound, "Enter the name of a package.");

            var command = new GenerateDocumentationCommand
            {
                Input = [source.Trim()],
                InputIsPackages = true,
                Output = OutputDirectory
            };

            if (Directory.Exists(OutputDirectory))
                Directory.Delete(OutputDirectory, true);

            var watch = Stopwatch.StartNew();
            await command.ExecuteAsync(token);
            watch.Stop();

            var pages = Directory.GetFiles(OutputDirectory, "*.md")
                .ToDictionary(Path.GetFileNameWithoutExtension, File.ReadAllText, StringComparer.OrdinalIgnoreCase);

            return new Documentation(command.ProductName, command.ProductVersion, pages, watch.Elapsed);
        }
    }
}
