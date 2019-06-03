using CommandLine;
using TagBites.Api.Cli;

namespace TagBites.Api
{
    class Program
    {
        static void Main(string[] args)
        {
            var parser = Parser.Default;
            var parserResult = parser.ParseArguments<GenerateIndexFileCommand, GenerateMarkdownDocsCommand>(args);

            parserResult
                .WithParsed<GenerateIndexFileCommand>(c => c.Execute())
                .WithParsed<GenerateMarkdownDocsCommand>(c => c.Execute())
                .WithNotParsed(errs =>
                {

                });
        }
    }
}
