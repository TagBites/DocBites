using System.Collections.Generic;
using System.IO;
using System.Linq;
using CommandLine;
using TagBites.Api.Docs;
using TagBites.Markdown;
using TagBites.Reflection;

namespace TagBites.Api.Cli
{
    [Verb("docs", HelpText = "Generates API documentation in markdown")]
    class GenerateMarkdownDocsCommand : Command
    {
        [Required]
        [Option('i', "input", HelpText = "List of assemblies or directories")]
        public IEnumerable<string> Input { get; set; }

        //[Required]
        [Option('o', "output", HelpText = "Output file name or directory (if -separate)")]
        public string Output { get; set; }

        [Option('s', "separate", HelpText = "Types in separate files")]
        public bool TypesInSeparateFiles { get; set; }


        protected override void ExecuteCore()
        {
            var xmlFile = Path.ChangeExtension(Input.First(), ".xml");

            var document = new MarkdownDocument();
            var assembly = new AssemblyAnalyzer().Analyze(Input.First());

            var assemblyDocs = AssemblyDocumentation.Load(xmlFile);

            foreach (var type in assembly.Types)
            {
                var typeDocs = assemblyDocs.GetMember(type.GetDocsSignature());
                type.Summary = typeDocs?.Summary;

                foreach (var member in type.GetMembers())
                {
                    var memberDocs = assemblyDocs.GetMember(member.GetDocsSignature());
                    member.Summary = memberDocs?.Summary;

                    if (memberDocs == null)
                        ;
                }
            }

            new DocumentationBuilder().CreateAssemblyDocs(document, assembly);
        }
    }
}
