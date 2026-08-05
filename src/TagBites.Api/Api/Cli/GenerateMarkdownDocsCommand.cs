using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using CommandLine;
using Lucene.Net.Support;
using TagBites.Api.Docs;
using TagBites.IO;
using TagBites.Reflection;

namespace TagBites.Api.Cli
{
    [Verb("docs", HelpText = "Generates API documentation in markdown")]
    class GenerateMarkdownDocsCommand : Command
    {
        [Required]
        [Option('o', "output", HelpText = "Output directory name or container file name (if -container is specified)")]
        public string Output { get; set; }

        [Required]
        [Option('i', "input", HelpText = "List of assemblies or directories")]
        public IEnumerable<string> Input { get; set; }

        [Option('d', "docs", HelpText = "Docs directory")]
        public string Docs { get; set; }

        //[Option('s', "separate", HelpText = "Members in separate files")]
        //public bool MembersInSeparateFiles { get; set; }

        //[Option('n', "np", HelpText = "Nuget package")]
        //public string NugetPackage { get; set; }

        [Option('s', "sio", HelpText = "Search index output file name")]
        public string SearchIndexOutput { get; set; }

        [Required]
        [Option('u', "url", HelpText = "API root url")]
        public string RootUrl { get; set; }
        public string ApiRootUrl => (RootUrl?.Replace("\\", "/").TrimEnd('/') ?? "") + "/api";
        public string DocsRootUrl => (RootUrl?.Replace("\\", "/").TrimEnd('/') ?? "") + "/docs";

        [Option('c', "container", HelpText = "Container type (db, zip)")]
        public string ContainerType { get; set; }

        [Option('r', "relative", HelpText = "Use relative links between api pages")]
        public bool RelativeLinks { get; set; }

        [Option('p', "product", HelpText = "Product name written on every page")]
        public string ProductName { get; set; }

        [Option("pv", HelpText = "Product version written next to its name")]
        public string ProductVersion { get; set; }

        [Option("h1", HelpText = "Start type pages with a h1 title header")]
        public bool TitleHeaders { get; set; }

        [Option('f', "menufilter", HelpText = "File to filter api menu (full type names)")]
        public string MenuFilterFileName { get; set; }


        protected override void ExecuteCore()
        {
            // Create container
            Func<IFileSystemContainer> containerCreator;
            switch (ContainerType?.ToLower())
            {
                case "zip":
                    File.Delete(Output);
                    containerCreator = () => new ZipFileSystemContainer(Output);
                    break;
                default:
                    if (!string.IsNullOrEmpty(ContainerType))
                        throw new Exception("Not supported container name.");

                    containerCreator = () => new FakeFileSystemContainer(Output);
                    break;
            }

            // Load product
            var product = new ProductModel { Name = ProductName, Version = ProductVersion };
            product.Assemblies.AddRange(AssemblyAnalyzer.LoadAssemblies(Input));

            // Load documentation
            var referenceResolver = new ApiDocumentationReferenceResolver { UseRelativeUrls = RelativeLinks };

            Parallel.ForEach(product.Assemblies, assembly => referenceResolver.AddAssembly(assembly, ApiRootUrl, false));
            product.LoadDocumentation(referenceResolver);

            Console.WriteLine("Documentation loaded");

            // Create API documentation
            var build = new DocumentationBuilder(product, referenceResolver);
            build.DocsDirectory = Docs;
            build.RootUrl = RootUrl;
            build.MenuFilterFileName = MenuFilterFileName;
            build.TitleHeaders = TitleHeaders;

            Console.WriteLine("Creating documentation ...");
            using (var container = containerCreator())
                build.BuildDocumentation(container, SearchIndexOutput);

            Console.WriteLine("Done.");
        }
    }
}
