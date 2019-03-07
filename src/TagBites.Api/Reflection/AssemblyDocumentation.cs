using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace TagBites.Reflection
{
    public class AssemblyDocumentation
    {
        private readonly Dictionary<string, Member> _members = new Dictionary<string, Member>();

        public ICollection<Member> Members => _members.Values;


        public Member GetMember(MemberType type, string memberFullName)
        {
            var key = (char)type + ":" + memberFullName;
            return GetMember(key);
        }
        public Member GetMember(string docsSignature)
        {
            return _members.TryGetValue(docsSignature, out var member) ? member : null;
        }

        public static AssemblyDocumentation Load(string assemblyDocumentationXmlFileName)
        {
            var docs = new AssemblyDocumentation();
            var items = Parse(XDocument.Load(assemblyDocumentationXmlFileName), "");

            foreach (var item in items)
                docs._members.Add(item.ToString(), item);

            return docs;
        }
        private static IEnumerable<Member> Parse(XDocument xDocument, string namespaceMatch)
        {
            foreach (var member in xDocument.Descendants("member"))
            {
                var signature = member.Attribute("name")?.Value ?? String.Empty;
                if (string.IsNullOrEmpty(signature))
                    continue;

                var match = Regex.Match(signature, @"(.):(.+)\.([^.()]+)?(\(.+\)|$)");
                if (!match.Groups[1].Success)
                    continue;

                var memberType = (MemberType)match.Groups[1].Value.FirstOrDefault();
                if (memberType == MemberType.None)
                    continue;

                var className = (memberType == MemberType.Type)
                    ? match.Groups[2].Value + "." + match.Groups[3].Value
                    : match.Groups[2].Value;
                var memberName = match.Groups[3].Value;

                var summaryXml = member.Elements("summary").FirstOrDefault()?.ToString()
                    ?? member.Element("summary")?.ToString()
                    ?? "";
                summaryXml = Regex.Replace(summaryXml, @"<\/?summary>", string.Empty);
                summaryXml = Regex.Replace(summaryXml, @"<para\s*/>", Environment.NewLine);
                summaryXml = Regex.Replace(summaryXml, @"<see cref=""\w:([^\""]*)""\s*\/>", m => ResolveSeeElement(m, namespaceMatch));

                var summary = Regex.Replace(summaryXml, @"<(type)*paramref name=""([^\""]*)""\s*\/>", e => $"`{e.Groups[1].Value}`");
                if (summary != "")
                    summary = string.Join("  ", summary.Split(new[] { "\r", "\n", "\t" }, StringSplitOptions.RemoveEmptyEntries).Select(y => y.Trim()).Where(y => !string.IsNullOrEmpty(y)));

                var returns = ((string)member.Element("returns")) ?? "";
                var remarks = ((string)member.Element("remarks")) ?? "";
                var parameters = member.Elements("param")
                    .Select(y => Tuple.Create(y.Attribute("name")?.Value.Trim(), y.Value.Trim()))
                    .Where(x => !string.IsNullOrEmpty(x.Item1) && !string.IsNullOrEmpty(x.Item2))
                    .GroupBy(x => x.Item1)
                    .Select(x => new Parameter(x.Key, string.Join(" ", x)))
                    .ToList();

                yield return new Member
                {
                    Signature = signature.Substring(2),
                    MemberType = memberType,
                    DeclaringTypeName = className,
                    MemberName = memberName,
                    Summary = summary.Trim(),
                    Remarks = remarks.Trim(),
                    Parameters = parameters.AsReadOnly(),
                    Returns = returns.Trim()
                };
            }
        }
        private static string ResolveSeeElement(Match m, string ns)
        {
            var typeName = m.Groups[1].Value;
            if (!string.IsNullOrWhiteSpace(ns))
            {
                if (typeName.StartsWith(ns))
                {
                    return $"[{typeName}]({Regex.Replace(typeName, $"\\.(?:.(?!\\.))+$", me => me.Groups[0].Value.Replace(".", "#").ToLower())})";
                }
            }
            return $"`{typeName}`";
        }

        public enum MemberType
        {
            None = 0,
            Field = 'F',
            Property = 'P',
            Type = 'T',
            Event = 'E',
            Method = 'M'
        }
        public class Member
        {
            public string Signature { get; internal set; }
            public MemberType MemberType { get; internal set; }
            public string DeclaringTypeName { get; internal set; }
            public string MemberName { get; internal set; }
            public string Summary { get; internal set; }
            public string Remarks { get; internal set; }
            public IList<Parameter> Parameters { get; internal set; }
            public string Returns { get; internal set; }


            public override string ToString() => (char)MemberType + ":" + Signature;
        }
        public class Parameter
        {
            public string Name { get; }
            public string Description { get; }

            public Parameter(string name, string description)
            {
                Name = name;
                Description = description;
            }
        }
    }
}
