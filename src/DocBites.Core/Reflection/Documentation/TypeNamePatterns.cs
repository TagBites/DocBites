using System.Text.RegularExpressions;

namespace DocBites.Reflection
{
    /// <summary>
    /// Type and namespace names, separated by a comma or a semicolon, each an exact name
    /// or a pattern with <c>*</c>.
    /// </summary>
    public class TypeNamePatterns
    {
        private static readonly char[] s_separators = [',', ';'];

        private readonly HashSet<string> _names = [];
        private readonly List<Regex> _patterns = [];

        public bool IsEmpty => _names.Count == 0 && _patterns.Count == 0;

        public TypeNamePatterns(string names)
        {
            if (string.IsNullOrEmpty(names))
                return;

            foreach (var entry in names.Split(s_separators, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).Where(x => x.Length > 0))
                if (entry.Contains('*'))
                    _patterns.Add(new Regex("^" + string.Join(".*", entry.Split('*').Select(Regex.Escape)) + "$"));
                else
                    _names.Add(entry);
        }


        public bool Matches(string fullTypeName)
        {
            if (IsEmpty || string.IsNullOrEmpty(fullTypeName))
                return false;

            if (_names.Contains(fullTypeName))
                return true;

            foreach (var name in _names)
                if (fullTypeName.Length > name.Length
                    && fullTypeName[name.Length] == '.'
                    && fullTypeName.StartsWith(name, StringComparison.Ordinal))
                    return true;

            foreach (var pattern in _patterns)
                if (pattern.IsMatch(fullTypeName))
                    return true;

            return false;
        }
    }
}
