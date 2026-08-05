using CommandLine;
using TagBites.Api.Cli;

namespace TagBites.Api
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
