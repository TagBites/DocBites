using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CommandLine;
using TagBites.Api.Docs;
using TagBites.Indexes;
using TagBites.IO;
using TagBites.Markdown;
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

        //[Option('s', "separate", HelpText = "Members in separate files")]
        //public bool MembersInSeparateFiles { get; set; }

        //[Option('n', "np", HelpText = "Nuget package")]
        //public string NugetPackage { get; set; }

        [Option('s', "sio", HelpText = "Search index output file name")]
        public string SearchIndexOutput { get; set; }

        [Required]
        [Option('u', "url", HelpText = "API root url")]
        public string ApiRootUrl { get; set; }

        [Option('c', "container", HelpText = "Container type (db, zip)")]
        public string ContainerType { get; set; }

        //[Option('n', "ns", HelpText = "List of allowed namespaces")]
        //public IEnumerable<string> Namespaces { get; set; }


        protected override void ExecuteCore()
        {
            //using (var searchIndex = new SearchIndexBuilder("index.sidx"))
            //{
            //    searchIndex.Index("/docs/readme.md", "Readme File Title", "This is an example of readme text file content.");
            //    searchIndex.Index("/docs/start.md", "Start File Title", "This is an example of start text file content.");
            //}
            //using (var searchIndex = new SearchIndex("index.sidx"))
            //{
            //    var results = searchIndex.Search("file content");

            //    for (var i = 0; i < results.Count; i++)
            //    {
            //        var result = results[i];
            //        Console.WriteLine("{0}. {1}", i + 1, result.Title);
            //        Console.WriteLine(result.Preview);
            //        Console.WriteLine("Url: {0}", result.Url);
            //        Console.WriteLine();
            //    }
            //}

            // 1. Readme File Title
            // This is an example of readme text <mark>file</mark> <mark>content</mark>.
            // Url: /docs/readme.md
            //
            // 2. Start File Title
            // This is an example of start text <mark>file</mark> <mark>content</mark>.
            // Url: /docs/start.md

            //{
            //    var s = DateTime.Now;

            //    using (var searchIndex = new SearchIndex(SearchIndexOutput))
            //    {
            //        for (var i = 0; i < 1000; i++)
            //            searchIndex.Search("podstawie modelu w trybie");
            //    }

            //    var e = DateTime.Now;
            //    Console.WriteLine($"{(e - s).TotalMilliseconds:0.00} ms");
            //    Console.ReadLine();
            //}
            //return;

            // Create container
            Func<IFileSystemContainer> containerCreator;
            switch (ContainerType?.ToLower())
            {
                case "db":
                    File.Delete(Output);
                    containerCreator = () => new LiteDbFileSystemContainer(Output);
                    break;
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

            // Load assemblies
            List<(AssemblyModel Model, string Path)> assemblies = new List<(AssemblyModel, string)>();
            var analyzer = new AssemblyAnalyzer();
            var linkProvider = new DocumentationReferenceResolver();

            var allFiles = Input.SelectMany(input =>
            {
                return input.Contains("*")
                    ? Directory.GetFiles(Path.GetDirectoryName(input) ?? "/", Path.GetFileName(input))
                    : new[] { input };
            }).ToList();


            Parallel.ForEach(allFiles, file =>
            {
                var assembly = analyzer.Analyze(file);
                linkProvider.AddAssembly(assembly, ApiRootUrl, false);

                assemblies.Add((assembly, file));
                Console.WriteLine("Done {0} (loaded types: {1})", assembly.AssemblyName, assembly.Types.Count);
            });

            // Load documentation
            foreach (var item in assemblies)
            {
                var xmlFile = Path.ChangeExtension(item.Path, ".xml");
                if (File.Exists(xmlFile))
                {
                    var assemblyDocs = new AssemblyDocumentation();
                    assemblyDocs.ReferenceResolver = linkProvider;
                    assemblyDocs.Load(xmlFile);

                    if (assemblyDocs.AssemblyName == item.Model.AssemblyName)
                        item.Model.LoadDocumentation(assemblyDocs);
                }
            }

            // Create API documentation
            Console.WriteLine("Creating documentation ...");

            using (var container = containerCreator())
            {
                var builder = new DocumentationBuilder();

                // Create Index
                {
                    var indexDocument = new MarkdownDocument();
                    var list = indexDocument.AddList();
                    list.AddElement(MarkdownSyntax.Link("Summary", ApiRootUrl));

                    var namespaces = assemblies.SelectMany(x => x.Model.Types).GroupBy(x => x.Namespace).OrderBy(x => x.Key);
                    foreach (var ns in namespaces)
                    {
                        var types = ns.OrderBy(x => x.Name.EndsWith("EventArgs"))
                            .ThenBy(x => x.Name.EndsWith("Exception"))
                            .ThenBy(x => x.Name);

                        indexDocument.AddHeader(6, ns.Key);
                        list = indexDocument.AddList();

                        foreach (var type in types)
                        {
                            var name = type.GetFriendlyName();
                            name = ToWbrWrapName(name);
                            var link = linkProvider.Resolve(null, type.GetDocsSignature(), false);

                            list.AddElement(MarkdownSyntax.Link(name, link));
                        }
                    }

                    using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(indexDocument.ToString())))
                        container.WriteFileAsync("_index.md", ms).Wait();
                }

                // Create Summary
                {
                    var summaryDocument = new MarkdownDocument();

                    summaryDocument.AddHeader(1, "API Summary");
                    summaryDocument.AddHeader(2, "Important Classes");

                    var list = summaryDocument.AddList();

                    var types = assemblies.SelectMany(x => x.Model.Types)
                        .Where(x => !x.Name.EndsWith("EventArgs") && !x.Name.EndsWith("Exception") && (x.Kind == TypeKind.Class || x.Kind == TypeKind.Interface))
                        .OrderBy(x => x.Name);
                    foreach (var type in types)
                    {
                        var name = type.GetFriendlyName();
                        name = ToWbrWrapName(name);
                        var link = linkProvider.Resolve(null, type.GetDocsSignature(), false);

                        list.AddElement(MarkdownSyntax.Link(name, link));
                    }

                    using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(summaryDocument.ToString())))
                        container.WriteFileAsync("_summary.md", ms).Wait();
                }

                // Types
                foreach (var assembly in assemblies)
                    foreach (var type in assembly.Model.Types)
                    {
                        var document = new MarkdownDocument();
                        builder.WriteTypeDoc(document, type);

                        var fileName = DocumentationReferenceResolver.CorrectMemberUrlName(type.GetDocsSignatureString().Substring(2)) + ".md";
                        var fileContent = document.ToString();

                        using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(fileContent)))
                            container.WriteFileAsync(fileName, ms).Wait();
                    }
            }

            // Create search index
            Console.WriteLine("Creating search index ...");

            using (var searchIndex = new SearchIndexBuilder(SearchIndexOutput))
            {
                foreach (var assembly in assemblies)
                    foreach (var type in assembly.Model.Types)
                    {
                        var url = linkProvider.Resolve(null, type.GetDocsSignature(), false);
                        searchIndex.Index(url, DocumentationBuilder.GetTypeTitle(type), DocumentationBuilder.GetTypeText(type));

                        foreach (var member in type.GetMembers())
                        {
                            url = linkProvider.Resolve(null, member.GetDocsSignature(), false);
                            searchIndex.Index(url, DocumentationBuilder.GetMemberTitle(member), DocumentationBuilder.GetMemberText(member));
                        }
                    }
            }
        }

        private string ToWbrWrapName(string name)
        {
            var sb = new StringBuilder(name.Length * 2);

            for (var i = 0; i < name.Length; i++)
            {
                if (i > 0 && char.IsUpper(name[i]) && !char.IsUpper(name[i - 1]))
                    sb.Append("<wbr>");

                sb.Append(name[i]);
            }

            return sb.ToString();
        }
    }
}
