using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace DocBites.Reflection
{
    public class AssemblyDocumentation
    {
        private static readonly string[] s_sectionElements = { "returns", "value", "param", "typeparam", "exception", "remarks", "example" };

        private readonly Dictionary<string, AssemblyDocumentationMember> _members = new Dictionary<string, AssemblyDocumentationMember>();

        public IApiDocumentationReferenceResolver ReferenceResolver { get; set; }

        public string AssemblyName { get; private set; }
        public ICollection<AssemblyDocumentationMember> Members => _members.Values;


        public void Load(string assemblyDocumentationXmlFileName)
        {
            if (assemblyDocumentationXmlFileName == null)
                throw new ArgumentNullException(nameof(assemblyDocumentationXmlFileName));

            Load(XDocument.Load(assemblyDocumentationXmlFileName));
        }
        public void Load(System.IO.Stream assemblyDocumentationXml)
        {
            ArgumentNullException.ThrowIfNull(assemblyDocumentationXml);

            Load(XDocument.Load(assemblyDocumentationXml));
        }
        public void Load(XDocument assemblyDocumentationXml)
        {
            if (assemblyDocumentationXml == null)
                throw new ArgumentNullException(nameof(assemblyDocumentationXml));

            _members.Clear();
            AssemblyName = assemblyDocumentationXml.Root?.Element("assembly")?.Element("name")?.Value;

            foreach (var xMember in assemblyDocumentationXml.Descendants("member"))
            {
                var signature = xMember.Attribute("name")?.Value ?? String.Empty;
                if (string.IsNullOrEmpty(signature))
                    continue;

                if (!AssemblyDocumentationMemberSignature.TryParse(signature, out var s))
                    continue;

                LiftMisplacedSections(xMember);

                var summary = GetElementText(s, xMember.Element("summary"));
                var remarks = GetElementText(s, xMember.Element("remarks"));
                var examples = GetElementText(s, xMember.Element("example"));
                var returns = GetElementText(s, xMember.Element("returns") ?? xMember.Element("value"));
                var parameters = xMember.Elements("param")
                    .Select(y => Tuple.Create(y.Attribute("name")?.Value.Trim(), GetElementText(s, y)))
                    .Where(x => !string.IsNullOrEmpty(x.Item1) && !string.IsNullOrEmpty(x.Item2))
                    .GroupBy(x => x.Item1)
                    .Select(x => new AssemblyDocumentationParameter(x.Key, string.Join(" ", x.Select(y => y.Item2))))
                    .ToList();

                var typeParameters = xMember.Elements("typeparam")
                    .Select(y => Tuple.Create(y.Attribute("name")?.Value.Trim(), GetElementText(s, y)))
                    .Where(x => !string.IsNullOrEmpty(x.Item1) && !string.IsNullOrEmpty(x.Item2))
                    .GroupBy(x => x.Item1)
                    .Select(x => new AssemblyDocumentationParameter(x.Key, string.Join(" ", x.Select(y => y.Item2))))
                    .ToList();

                var exceptions = xMember.Elements("exception")
                    .Select(x => new AssemblyDocumentationException(ResolveCref(s, x.Attribute("cref")?.Value), GetElementText(s, x)))
                    .Where(x => !string.IsNullOrEmpty(x.Type) || !string.IsNullOrEmpty(x.Description))
                    .ToList();

                var inheritdoc = xMember.Element("inheritdoc");

                var member = new AssemblyDocumentationMember
                {
                    Signature = s,
                    Summary = summary.Trim(),
                    Remarks = remarks.Trim(),
                    Examples = examples.Trim(),
                    Parameters = parameters.AsReadOnly(),
                    TypeParameters = typeParameters.AsReadOnly(),
                    Exceptions = exceptions.AsReadOnly(),
                    Returns = returns.Trim(),
                    InheritFrom = inheritdoc?.Attribute("cref")?.Value,
                    InheritsFromBase = inheritdoc != null && inheritdoc.Attribute("cref") == null
                };
                _members[member.ToString()] = member;
            }

            foreach (var member in _members.Values)
                InheritDocumentation(member, new HashSet<string>());
        }
        private void InheritDocumentation(AssemblyDocumentationMember member, ISet<string> visited)
        {
            if (string.IsNullOrEmpty(member.InheritFrom)
                || !visited.Add(member.ToString())
                || !_members.TryGetValue(member.InheritFrom, out var source))
                return;

            InheritDocumentation(source, visited);

            if (string.IsNullOrEmpty(member.Summary))
                member.Summary = source.Summary;
            if (string.IsNullOrEmpty(member.Remarks))
                member.Remarks = source.Remarks;
            if (string.IsNullOrEmpty(member.Examples))
                member.Examples = source.Examples;
            if (string.IsNullOrEmpty(member.Returns))
                member.Returns = source.Returns;

            if (member.Parameters.Count == 0)
                member.Parameters = source.Parameters;
            if (member.TypeParameters.Count == 0)
                member.TypeParameters = source.TypeParameters;
            if (member.Exceptions.Count == 0)
                member.Exceptions = source.Exceptions;
        }
        private static void LiftMisplacedSections(XElement member)
        {
            // A section nested in the summary is copied to the output file as it stands, the compiler does not move it
            var summary = member.Element("summary");
            if (summary == null)
                return;

            foreach (var name in s_sectionElements)
                foreach (var section in summary.Descendants(name).ToList())
                {
                    section.Remove();
                    member.Add(section);
                }
        }
        private string GetElementText(AssemblyDocumentationMemberSignature member, XElement element)
        {
            if (element == null)
                return string.Empty;

            var xml = element.ToString();
            xml = Regex.Replace(xml, $@"<\/?{element.Name.LocalName}[^>]*>", string.Empty);

            // Code blocks keep their lines, the flattening below must not touch them
            var codeBlocks = new List<string>();
            xml = Regex.Replace(xml, @"<code>(.*?)<\/code>", x =>
            {
                codeBlocks.Add(x.Groups[1].Value);
                return "@@code@@" + (codeBlocks.Count - 1) + "@@code@@";
            }, RegexOptions.Singleline);

            // Breaks survive the flattening as markers, the lines they separate are joined into one text first
            xml = Regex.Replace(xml, @"<br\s*/?>", "@@break@@");
            xml = Regex.Replace(xml, @"<para\s*/>|<para>|<\/para>", "@@paragraph@@");

            // Lists
            var ordered = Regex.IsMatch(xml, @"<list[^>]*type=""number""");
            xml = Regex.Replace(xml, @"<listheader>.*?<\/listheader>", string.Empty, RegexOptions.Singleline);
            xml = Regex.Replace(xml, @"<item>\s*(?:<term>(?<term>.*?)<\/term>)?\s*(?:<description>)?(?<text>.*?)(?:<\/description>)?\s*<\/item>", x =>
            {
                var term = x.Groups["term"].Value.Trim();
                var text = x.Groups["text"].Value.Trim();

                return "@@line@@" + (ordered ? "1. " : "- ") + (term.Length > 0 ? $"**{term}** - {text}" : text);
            }, RegexOptions.Singleline);
            xml = Regex.Replace(xml, @"<\/?list[^>]*>", "@@paragraph@@");

            // References
            xml = Regex.Replace(xml, @"<see\s+cref=""([^\""]*)""\s*\/>", x => ResolveSeeElement(member, x));
            xml = Regex.Replace(xml, @"<see\s+cref=""([^\""]*)""\s*>.*?<\/see>", x => ResolveSeeElement(member, x), RegexOptions.Singleline);
            xml = Regex.Replace(xml, @"<seealso\s+cref=""([^\""]*)""\s*\/>", x => ResolveSeeElement(member, x));
            xml = Regex.Replace(xml, @"<(?:see|a)\s+href=""([^\""]*)""\s*>(.*?)<\/(?:see|a)>", x => $"[{x.Groups[2].Value.Trim()}]({x.Groups[1].Value})", RegexOptions.Singleline);
            xml = Regex.Replace(xml, @"<see\s+(?:langword|paramref)=""([^\""]*)""\s*\/?>", x => $"`{x.Groups[1].Value}`");

            // Inline markup
            xml = Regex.Replace(xml, @"<c>([^<]*)<\/c>", x => $"`{x.Groups[1].Value}`");
            xml = Regex.Replace(xml, @"<(?:type)?paramref\s+name=""([^\""]*)""\s*(?:\/>|>.*?<\/(?:type)?paramref>)", x => $"`{x.Groups[1].Value}`", RegexOptions.Singleline);
            xml = Regex.Replace(xml, @"<(?:b|strong)>(.*?)<\/(?:b|strong)>", x => $"**{x.Groups[1].Value}**", RegexOptions.Singleline);
            xml = Regex.Replace(xml, @"<(?:i|em)>(.*?)<\/(?:i|em)>", x => $"*{x.Groups[1].Value}*", RegexOptions.Singleline);

            // Anything left is unknown or malformed markup, its text is kept and the tag dropped
            xml = Regex.Replace(xml, @"<\/?[a-zA-Z][^>]*>", string.Empty);

            xml = System.Net.WebUtility.HtmlDecode(xml);

            var text = string.Join("  ", xml.Split(new[] { "\r", "\n", "\t" }, StringSplitOptions.RemoveEmptyEntries).Select(y => y.Trim()).Where(y => !string.IsNullOrEmpty(y)));

            for (var i = 0; i < codeBlocks.Count; i++)
                text = text.Replace("@@code@@" + i + "@@code@@", "\n```csharp\n" + FormatCodeBlock(codeBlocks[i]) + "\n```\n");

            text = Regex.Replace(text, @"\s*@@break@@\s*", "  \n");
            text = Regex.Replace(text, @"\s*@@line@@\s*", "\n");
            text = Regex.Replace(text, @"\s*@@paragraph@@\s*", "\n\n");

            return text.Trim();
        }
        private static string FormatCodeBlock(string code)
        {
            code = System.Net.WebUtility.HtmlDecode(code);

            var lines = code.Replace("\r", string.Empty).Split('\n').ToList();
            while (lines.Count > 0 && string.IsNullOrWhiteSpace(lines[0]))
                lines.RemoveAt(0);
            while (lines.Count > 0 && string.IsNullOrWhiteSpace(lines[lines.Count - 1]))
                lines.RemoveAt(lines.Count - 1);

            var indent = int.MaxValue;
            foreach (var line in lines)
                if (!string.IsNullOrWhiteSpace(line))
                    indent = Math.Min(indent, line.Length - line.TrimStart().Length);

            if (indent == int.MaxValue)
                indent = 0;

            return string.Join("\n", lines.Select(x => x.Length >= indent ? x.Substring(indent) : x));
        }
        private string ResolveSeeElement(AssemblyDocumentationMemberSignature element, Match m) => ResolveCref(element, m.Groups[1].Value) ?? string.Empty;
        private string ResolveCref(AssemblyDocumentationMemberSignature element, string cref)
        {
            if (string.IsNullOrEmpty(cref))
                return null;

            if (AssemblyDocumentationMemberSignature.TryParse(cref, out var signature))
                return ReferenceResolver?.Resolve(element, signature, true) ?? $"`{signature.SignatureWithoutKind}`";

            return $"`{cref}`";
        }

        public AssemblyDocumentationMember GetMember(AssemblyDocumentationMemberKind kind, string memberFullName) => GetMember((char)kind + ":" + memberFullName);
        public AssemblyDocumentationMember GetMember(string memberDocsSignature) => _members.TryGetValue(memberDocsSignature, out var member) ? member : null;
    }
}
