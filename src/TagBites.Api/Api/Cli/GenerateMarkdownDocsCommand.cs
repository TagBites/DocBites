using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using CommandLine;
using TagBites.Api.Docs;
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

        [Required]
        [Option('u', "url", HelpText = "API root url")]
        public string ApiRootUrl { get; set; }

        [Option('c', "container", HelpText = "Container type (db, zip)")]
        public string ContainerType { get; set; }


        protected override void ExecuteCore()
        {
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

            foreach (var input in Input)
            {
                var assembly = analyzer.Analyze(input);
                linkProvider.AddAssembly(assembly, ApiRootUrl, false);

                assemblies.Add((assembly, input));
            }

            // Load documentation
            foreach (var item in assemblies)
            {
                var xmlFile = Path.ChangeExtension(item.Path, ".xml");

                var assemblyDocs = new AssemblyDocumentation();
                assemblyDocs.ReferenceResolver = linkProvider;
                assemblyDocs.Load(xmlFile);

                item.Model.LoadDocumentation(assemblyDocs);
            }

            // Create API documentation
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

                    summaryDocument.AddHeader(1, "API");
                    summaryDocument.AddHeader(2, "Important Classes");

                    var list = summaryDocument.AddList();

                    var types = assemblies.SelectMany(x => x.Model.Types)
                        .Where(x => !x.Name.EndsWith("EventArgs") && !x.Name.EndsWith("Exception"))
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

                        using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(document.ToString())))
                            container.WriteFileAsync(fileName, ms).Wait();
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
