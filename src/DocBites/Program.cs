using CommandLine;
using DocBites.Cli;

namespace DocBites
{
    class Program
    {
        static void Main(string[] args)
        {
            var parser = Parser.Default;
            var parserResult = parser.ParseArguments<GenerateMarkdownDocsCommand>(args);

            parserResult
                .WithParsed<GenerateMarkdownDocsCommand>(c => c.Execute())
                .WithNotParsed(errs =>
                {

                });
        }
    }
}
