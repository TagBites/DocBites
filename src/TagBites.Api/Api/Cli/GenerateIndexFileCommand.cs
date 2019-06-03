using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CommandLine;
using Lucene.Net.Support;
using TagBites.Reflection;

namespace TagBites.Api.Cli
{
    [Verb("types", HelpText = "Generates txt file with list of all types")]
    class GenerateIndexFileCommand : Command
    {
        [Required]
        [Option('o', "output", HelpText = "Text file output")]
        public string Output { get; set; }

        [Required]
        [Option('i', "input", HelpText = "List of assemblies or directories")]
        public IEnumerable<string> Input { get; set; }


        protected override void ExecuteCore()
        {
            // Load product
            var product = new ProductModel();
            product.Assemblies.AddRange(AssemblyAnalyzer.LoadAssemblies(Input));

            // Create file
            using (var stream = File.Create(Output))
            using (var writer = new StreamWriter(stream))
            {
                var needNewLine = false;

                foreach (var assemblyModel in product.Assemblies.OrderBy(x => x.AssemblyName))
                {
                    if (needNewLine)
                        writer.WriteLine();

                    writer.WriteLine(assemblyModel.AssemblyName);
                    foreach (var typeModel in assemblyModel.Types.OrderBy(x => x.FullName))
                        writer.WriteLine(typeModel.FullName);

                    needNewLine = true;
                }
            }

            Console.WriteLine("Done.");
        }
    }
}
