using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace TagBites.Reflection
{
    public class AssemblyDocumentation
    {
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

                var summary = GetElementText(s, xMember.Element("summary"));
                var remarks = GetElementText(s, xMember.Element("remarks"));
                var returns = ((string)xMember.Element("returns")) ?? "";
                var parameters = xMember.Elements("param")
                    .Select(y => Tuple.Create(y.Attribute("name")?.Value.Trim(), y.Value.Trim()))
                    .Where(x => !string.IsNullOrEmpty(x.Item1) && !string.IsNullOrEmpty(x.Item2))
                    .GroupBy(x => x.Item1)
                    .Select(x => new AssemblyDocumentationParameter(x.Key, string.Join(" ", x.Select(y => y.Item2))))
                    .ToList();

                var member = new AssemblyDocumentationMember
                {
                    Signature = s,
                    Summary = summary.Trim(),
                    Remarks = remarks.Trim(),
                    Parameters = parameters.AsReadOnly(),
                    Returns = returns.Trim()
                };
                _members[member.ToString()] = member;
            }
        }
        private string GetElementText(AssemblyDocumentationMemberSignature member, XElement element)
        {
            if (element == null)
                return string.Empty;

            var xml = element.ToString();
            xml = Regex.Replace(xml, $@"<\/?{element.Name.LocalName}>", string.Empty);
            xml = Regex.Replace(xml, @"<para\s*/>", Environment.NewLine);
            xml = Regex.Replace(xml, @"<see cref=""([^\""]*)""\s*\/>", x => ResolveSeeElement(member, x));
            xml = Regex.Replace(xml, @"<seealso cref=""([^\""]*)""\s*\/>", x => ResolveSeeElement(member, x));
            xml = Regex.Replace(xml, @"<c>([^<]*)<\/c>", x => $"`{x.Groups[1].Value}`");
            xml = Regex.Replace(xml, @"<(type)*paramref name=""([^\""]*)""\s*\/>", x => $"`{x.Groups[2].Value}`");

            return string.Join("  ", xml.Split(new[] { "\r", "\n", "\t" }, StringSplitOptions.RemoveEmptyEntries).Select(y => y.Trim()).Where(y => !string.IsNullOrEmpty(y)));
        }
        private string ResolveSeeElement(AssemblyDocumentationMemberSignature element, Match m)
        {
            var name = m.Groups[1].Value;

            if (AssemblyDocumentationMemberSignature.TryParse(name, out var cref))
                return ReferenceResolver?.Resolve(element, cref, true) ?? $"`{cref.SignatureWithoutKind}`";

            return $"`{name}`";
        }

        public AssemblyDocumentationMember GetMember(AssemblyDocumentationMemberKind kind, string memberFullName) => GetMember((char)kind + ":" + memberFullName);
        public AssemblyDocumentationMember GetMember(string memberDocsSignature) => _members.TryGetValue(memberDocsSignature, out var member) ? member : null;
    }
}
