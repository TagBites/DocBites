using System;
using System.Collections.Generic;
using System.CommandLine;
using System.IO;
using System.Threading.Tasks;
using DocBites.Docs;
using DocBites.Reflection;
using TagBites.IO;
using TagBites.IO.Zip;

namespace DocBites
{
    class Program
    {
        static int Main(string[] args)
        {
            var input = new Argument<string[]>("input")
            {
                Description = "Assembly files, a file name may contain a wildcard",
                Arity = ArgumentArity.OneOrMore
            };
            // Every token that matches no option lands in the argument, an unknown option would be read as a file name
            input.Validators.Add(x =>
            {
                foreach (var token in x.Tokens)
                    if (token.Value.StartsWith('-'))
                        x.AddError($"Unrecognized option '{token.Value}'.");
                    else if (token.Value.IndexOfAny(['*', '?']) < 0 && !File.Exists(token.Value))
                        x.AddError($"Input '{token.Value}' does not exist.");
            });

            var output = new Option<string>("--output", "-o")
            {
                Description = "Output directory, or a file name ending with .zip",
                DefaultValueFactory = _ => Path.Combine("docs", "api")
            };
            var url = new Option<string>("--url", "-u")
            {
                Description = "Url the pages are published under, links between pages stay relative when it is not given"
            };
            var product = new Option<string>("--product", "-p")
            {
                Description = "Product name written on every page"
            };
            var productVersion = new Option<string>("--product-version")
            {
                Description = "Product version written next to its name"
            };
            var titleHeader = new Option<bool>("--title-header")
            {
                Description = "Start every type page with a h1 title header"
            };
            var includeHidden = new Option<bool>("--include-hidden")
            {
                Description = "Document types and members marked with EditorBrowsableState.Never"
            };
            var menuFilter = new Option<string>("--menu-filter", "-f")
            {
                Description = "File with full type names listed in the index, one per line"
            };

            var command = new RootCommand("Generates markdown API documentation for .NET assemblies.")
            {
                input, output, url, product, productVersion, titleHeader, includeHidden, menuFilter
            };

            command.SetAction(x =>
            {
                try
                {
                    Generate(
                        x.GetValue(input),
                        x.GetValue(output),
                        x.GetValue(url),
                        x.GetValue(product),
                        x.GetValue(productVersion),
                        x.GetValue(titleHeader),
                        x.GetValue(includeHidden),
                        x.GetValue(menuFilter));

                    return 0;
                }
                catch (FileNotFoundException e)
                {
                    Console.Error.WriteLine(e.Message);
                    return 1;
                }
            });

            return command.Parse(args).Invoke();
        }

        private static void Generate(IEnumerable<string> input, string output, string url, string product, string productVersion, bool titleHeader, bool includeHidden, string menuFilter)
        {
            var model = new ProductModel { Name = product, Version = productVersion };
            foreach (var assembly in AssemblyAnalyzer.LoadAssemblies(input))
                model.Assemblies.Add(assembly);

            var resolver = new ApiDocumentationReferenceResolver { UseRelativeUrls = string.IsNullOrEmpty(url) };

            Parallel.ForEach(model.Assemblies, x => resolver.AddAssembly(x, url));
            model.LoadDocumentation(resolver);

            Console.WriteLine("Documentation loaded.");

            var builder = new DocumentationBuilder(model, resolver)
            {
                MenuFilterFileName = menuFilter,
                TitleHeaders = titleHeader,
                IncludeHidden = includeHidden
            };

            using (var fileSystem = OpenOutput(output, out var directory))
                builder.BuildDocumentation(directory);

            Console.WriteLine("Documentation written to {0}.", output);
        }
        private static IDisposable OpenOutput(string output, out DirectoryLink directory)
        {
            if (!output.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            {
                directory = FileSystem.Local.GetDirectory(output);

                if (!directory.Exists)
                    directory.Create();

                return null;
            }

            File.Delete(output);

            var fileSystem = ZipFileSystem.Create(output);
            directory = fileSystem.GetDirectory("/");
            return fileSystem;
        }
    }
}
