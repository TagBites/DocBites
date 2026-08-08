using System.CommandLine;
using DocBites.Nuget;
using DocBites.Reflection;
using DocBites.Utils;

namespace DocBites
{
    class Program
    {
        static async Task<int> Main(string[] args)
        {
            var input = new Argument<string[]>("input")
            {
                Description = "Assembly or nupkg files, a file name may contain a wildcard. With --packages, package identifiers, each with an optional version after @",
                Arity = ArgumentArity.OneOrMore
            };
            var packages = new Option<bool>("--packages", "-p")
            {
                Description = "Read the arguments as package identifiers and download them from the feed"
            };
            var feed = new Option<string>("--feed")
            {
                Description = $"Address of the NuGet service index [default: {NugetFeed.DefaultServiceIndexUrl}]"
            };
            var feedUser = new Option<string>("--feed-user")
            {
                Description = "User name sent to the feed next to the token"
            };
            var feedToken = new Option<string>("--feed-token")
            {
                Description = "Token sent to the feed, used as the password of a basic authorization header"
            };
            var output = new Option<string>("--output", "-o")
            {
                Description = "Output directory, or a file name ending with .zip",
                DefaultValueFactory = _ => Path.Combine("docs", "api")
            };
            var url = new Option<string>("--url")
            {
                Description = "Url the pages are published under, links between pages stay relative when it is not given"
            };
            var product = new Option<string>("--product")
            {
                Description = "Product name written on every page"
            };
            var productVersion = new Option<string>("--product-version")
            {
                Description = "Product version written next to its name"
            };
            var includeTypes = new Option<string>("--include-types")
            {
                Description = "The only types and namespaces written to the documentation, separated by a comma or a semicolon, * allowed"
            };
            var excludeTypes = new Option<string>("--exclude-types")
            {
                Description = "Types and namespaces left out of the documentation, separated by a comma or a semicolon, * allowed"
            };
            var externalDocs = new Option<string[]>("--external-doc")
            {
                Description = "Documentation of another product to link to, written as <namespace>=<url>, repeat the option for more",
                HelpName = "namespace=url"
            };
            var linkExtension = new Option<string>("--link-extension")
            {
                Description = "Extension appended to a link between pages, md keeps browsing on a file host working"
            };
            var titleHeader = new Option<bool>("--title-header")
            {
                Description = "Start every type page with a h1 title header"
            };
            var includeHidden = new Option<bool>("--include-hidden")
            {
                Description = "Document types and members marked with EditorBrowsableState.Never"
            };
            var includeObsolete = new Option<bool>("--include-obsolete")
            {
                Description = "Document types and members marked with Obsolete"
            };
            var visibility = new Option<MemberAccess>("--visibility")
            {
                Description = "Lowest access modifier a member needs to be documented",
                DefaultValueFactory = _ => MemberAccess.Protected
            };
            var quiet = new Option<bool>("--quiet")
            {
                Description = "Write no progress messages"
            };

            externalDocs.Validators.Add(x =>
            {
                foreach (var token in x.Tokens)
                    if (GenerateDocumentationCommand.ParseExternalDoc(token.Value).Key == null)
                        x.AddError($"External documentation '{token.Value}' is not written as <namespace>=<url>.");
            });

            input.Validators.Add(x =>
            {
                foreach (var token in x.Tokens)
                    if (token.Value.StartsWith('-'))
                        x.AddError($"Unrecognized option '{token.Value}'.");
                    else if (!x.GetValue(packages) && token.Value.IndexOfAny(['*', '?']) < 0 && !File.Exists(token.Value))
                        x.AddError($"Input '{token.Value}' does not exist.");
            });

            var command = new RootCommand("Generates markdown API documentation for .NET assemblies.")
            {
                input, packages, feed, feedUser, feedToken, output, url, product, productVersion, includeTypes, excludeTypes, externalDocs, linkExtension, titleHeader, includeHidden, includeObsolete, visibility, quiet
            };

            command.SetAction(async (x, token) =>
            {
                ConsoleLog.IsEnabled = !x.GetValue(quiet);

                var generate = new GenerateDocumentationCommand
                {
                    Input = x.GetValue(input),
                    InputIsPackages = x.GetValue(packages),
                    Feed = x.GetValue(feed),
                    FeedUser = x.GetValue(feedUser),
                    FeedToken = x.GetValue(feedToken),
                    Output = x.GetValue(output),
                    Url = x.GetValue(url),
                    ProductName = x.GetValue(product),
                    ProductVersion = x.GetValue(productVersion),
                    IncludeTypes = x.GetValue(includeTypes),
                    ExcludeTypes = x.GetValue(excludeTypes),
                    ExternalDocs = (x.GetValue(externalDocs) ?? []).Select(GenerateDocumentationCommand.ParseExternalDoc).ToDictionary(y => y.Key, y => y.Value),
                    LinkExtension = x.GetValue(linkExtension),
                    TitleHeader = x.GetValue(titleHeader),
                    IncludeHidden = x.GetValue(includeHidden),
                    IncludeObsolete = x.GetValue(includeObsolete),
                    MinimalAccess = x.GetValue(visibility)
                };

                try
                {
                    await generate.ExecuteAsync(token);
                    return 0;
                }
                catch (Exception e) when (e is FileNotFoundException or NugetPackageException)
                {
                    Console.Error.WriteLine(e.Message);
                    return 1;
                }
            });

            return await command.Parse(args).InvokeAsync();
        }
    }
}
