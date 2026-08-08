using DocBites.Docs;
using DocBites.Nuget;
using DocBites.Reflection;
using DocBites.Utils;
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
        /// The only types and namespaces written to the documentation, separated by a comma or a
        /// semicolon, each an exact name or a pattern with <c>*</c>. Empty leaves every type in.
        /// </summary>
        public string IncludeTypes { get; set; }

        /// <summary>
        /// Types and namespaces left out of the documentation, written the same way, and applied
        /// after <see cref="IncludeTypes"/>. A reference to one of them carries no link.
        /// </summary>
        public string ExcludeTypes { get; set; }

        /// <summary>
        /// Extension appended to a link between pages, with or without the leading dot. Empty by default.
        /// </summary>
        public string LinkExtension { get; set; }

        /// <summary>
        /// Documentation of another product, keyed by namespace and addressed.
        /// </summary>
        public IDictionary<string, string> ExternalDocs { get; set; }

        /// <summary>
        /// Whether every type page starts with a h1 title header. Default: <c>false</c>.
        /// </summary>
        public bool TitleHeader { get; set; }

        /// <summary>
        /// Whether members marked with <c>EditorBrowsableState.Never</c> are documented. Default: <c>false</c>.
        /// </summary>
        public bool IncludeHidden { get; set; }

        /// <summary>
        /// Whether members marked with <c>Obsolete</c> are documented. Default: <c>false</c>.
        /// </summary>
        public bool IncludeObsolete { get; set; }

        /// <summary>
        /// Lowest access modifier a member needs to be documented. Default: <c>Protected</c>.
        /// </summary>
        public MemberAccess MinimalAccess { get; set; } = MemberAccess.Protected;

        /// <summary>
        /// Assemblies the documented ones were built against. Without the one holding it,
        /// a custom attribute with an enum argument stays unread.
        /// </summary>
        public ReferenceAssemblyResolver References { get; set; }


        public async Task ExecuteAsync(CancellationToken token = default)
        {
            var packages = new List<NugetPackage>();

            try
            {
                var assemblies = await LoadAssembliesAsync(packages, token).ConfigureAwait(false);
                var product = new ProductModel { Name = ProductName, Version = ProductVersion };

                foreach (var assembly in assemblies)
                    product.Assemblies.Add(assembly);

                var resolver = new ApiDocumentationReferenceResolver
                {
                    UseRelativeUrls = string.IsNullOrEmpty(Url),
                    LinkExtension = LinkExtension
                };
                var builder = new DocumentationBuilder(product, resolver)
                {
                    TitleHeaders = TitleHeader,
                    IncludeHidden = IncludeHidden,
                    IncludeObsolete = IncludeObsolete,
                    IncludeTypes = new TypeNamePatterns(IncludeTypes),
                    ExcludeTypes = new TypeNamePatterns(ExcludeTypes)
                };

                // A type left out of the documentation has no page, so a reference to it must not link to one
                resolver.IsDocumented = builder.IsDocumented;

                foreach (var entry in ExternalDocs ?? new Dictionary<string, string>())
                    resolver.AddExternalDocumentation(entry.Key, entry.Value);

                Parallel.ForEach(product.Assemblies, x => resolver.AddAssembly(x, Url));
                product.LoadDocumentation(resolver);

                ConsoleLog.WriteLine("Documentation loaded.");

                using (var _ = OpenOutput(out var directory))
                    builder.BuildDocumentation(directory);

                ConsoleLog.WriteLine("Documentation written to {0}.", Output);
            }
            finally
            {
                foreach (var package in packages)
                    package.Dispose();
            }
        }

        private async Task<IList<AssemblyModel>> LoadAssembliesAsync(IList<NugetPackage> packages, CancellationToken token)
        {
            var files = new List<FileLink>();

            if (!InputIsPackages)
            {
                var assemblies = new List<string>();

                foreach (var source in Input)
                    if (source.EndsWith(".nupkg", StringComparison.OrdinalIgnoreCase))
                    {
                        var package = NugetPackage.Open(source);

                        packages.Add(package);
                        files.AddRange(package.GetLibraries());
                    }
                    else
                        assemblies.Add(source);

                if (assemblies.Count > 0)
                    files.AddRange(AssemblyAnalyzer.ResolveFiles(assemblies));
            }
            else
            {
                var feed = new NugetFeed(Feed) { User = FeedUser, Token = FeedToken };

                foreach (var source in Input)
                {
                    var (id, version) = NugetFeed.ParseSource(source);
                    var package = await feed.GetPackageAsync(id, version, token).ConfigureAwait(false);

                    packages.Add(package);
                    files.AddRange(package.GetLibraries());
                }
            }

            if (packages.Count == 1 && string.IsNullOrEmpty(ProductName))
            {
                ProductName = packages[0].Id;
                ProductVersion ??= packages[0].Version;
            }

            return AssemblyAnalyzer.LoadAssemblies(files, MinimalAccess, References);
        }
        private FileSystem OpenOutput(out DirectoryLink directory)
        {
            if (!Output.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            {
                directory = FileSystem.Local.GetDirectory(Path.GetFullPath(Output));

                if (!directory.Exists)
                    directory.Create();

                return null;
            }

            File.Delete(Output);

            var archive = ZipFileSystem.Create(Output);
            directory = archive.GetDirectory("/");
            return archive;
        }

        /// <summary>
        /// Splits an entry of <see cref="ExternalDocs"/> written as <c>namespace=url</c>.
        /// </summary>
        public static KeyValuePair<string, string> ParseExternalDoc(string entry)
        {
            ArgumentNullException.ThrowIfNull(entry);

            var separator = entry.IndexOf('=');

            return separator > 0 && separator < entry.Length - 1
                ? new KeyValuePair<string, string>(entry[..separator].Trim(), entry[(separator + 1)..].Trim())
                : new KeyValuePair<string, string>(null, null);
        }
    }
}
