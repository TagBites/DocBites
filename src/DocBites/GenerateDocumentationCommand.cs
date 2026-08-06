using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DocBites.Docs;
using DocBites.Nuget;
using DocBites.Reflection;
using TagBites.IO;
using TagBites.IO.Zip;

namespace DocBites
{
    /// <summary>
    /// Generates markdown API documentation for assemblies or packages.
    /// </summary>
    public class GenerateDocumentationCommand
    {
        /// <summary>
        /// Assembly files, wildcards allowed, or package identifiers, each with an optional version after <c>@</c>.
        /// </summary>
        public IList<string> Input { get; set; } = new List<string>();

        /// <summary>
        /// Whether <see cref="Input"/> holds package identifiers. Default: <c>false</c>.
        /// </summary>
        public bool InputIsPackages { get; set; }

        /// <summary>
        /// Address of the NuGet service index. Default: <c>https://api.nuget.org/v3/index.json</c>.
        /// </summary>
        public string Feed { get; set; }
        public string FeedUser { get; set; }
        public string FeedToken { get; set; }

        /// <summary>
        /// Output directory, or a file name ending with <c>.zip</c>.
        /// </summary>
        public string Output { get; set; } = Path.Combine("docs", "api");

        /// <summary>
        /// Url the pages are published under. Links between pages stay relative when it is empty.
        /// </summary>
        public string Url { get; set; }

        /// <summary>
        /// Product written on every page. A single package fills both when they are empty.
        /// </summary>
        public string ProductName { get; set; }
        public string ProductVersion { get; set; }

        /// <summary>
        /// Whether every type page starts with a h1 title header. Default: <c>false</c>.
        /// </summary>
        public bool TitleHeader { get; set; }

        /// <summary>
        /// Whether members marked with <c>EditorBrowsableState.Never</c> are documented. Default: <c>false</c>.
        /// </summary>
        public bool IncludeHidden { get; set; }

        /// <summary>
        /// File with full type names listed in the index, one per line.
        /// </summary>
        public string MenuFilterFileName { get; set; }


        public void Execute() => ExecuteAsync().GetAwaiter().GetResult();
        public async Task ExecuteAsync(CancellationToken token = default)
        {
            var packages = new List<NugetPackage>();

            try
            {
                var assemblies = await LoadAssembliesAsync(packages, token).ConfigureAwait(false);
                var product = new ProductModel { Name = ProductName, Version = ProductVersion };

                foreach (var assembly in assemblies)
                    product.Assemblies.Add(assembly);

                var resolver = new ApiDocumentationReferenceResolver { UseRelativeUrls = string.IsNullOrEmpty(Url) };

                Parallel.ForEach(product.Assemblies, x => resolver.AddAssembly(x, Url));
                product.LoadDocumentation(resolver);

                Console.WriteLine("Documentation loaded.");

                var builder = new DocumentationBuilder(product, resolver)
                {
                    MenuFilterFileName = MenuFilterFileName,
                    TitleHeaders = TitleHeader,
                    IncludeHidden = IncludeHidden
                };

                using (var archive = OpenOutput(out var directory))
                    builder.BuildDocumentation(directory);

                Console.WriteLine("Documentation written to {0}.", Output);
            }
            finally
            {
                foreach (var package in packages)
                    package.Dispose();
            }
        }

        private async Task<IList<AssemblyModel>> LoadAssembliesAsync(IList<NugetPackage> packages, CancellationToken token)
        {
            if (!InputIsPackages)
                return AssemblyAnalyzer.LoadAssemblies(Input);

            var feed = new NugetFeed(Feed) { User = FeedUser, Token = FeedToken };
            var files = new List<FileLink>();

            foreach (var source in Input)
            {
                var (id, version) = NugetFeed.ParseSource(source);
                var package = await feed.GetPackageAsync(id, version, token).ConfigureAwait(false);

                packages.Add(package);
                files.AddRange(package.GetLibraries());
            }

            if (packages.Count == 1 && string.IsNullOrEmpty(ProductName))
            {
                ProductName = packages[0].Id;
                ProductVersion ??= packages[0].Version;
            }

            return AssemblyAnalyzer.LoadAssemblies(files);
        }
        private IDisposable OpenOutput(out DirectoryLink directory)
        {
            if (!Output.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            {
                directory = FileSystem.Local.GetDirectory(Output);

                if (!directory.Exists)
                    directory.Create();

                return null;
            }

            File.Delete(Output);

            var archive = ZipFileSystem.Create(Output);
            directory = archive.GetDirectory("/");
            return archive;
        }
    }
}
