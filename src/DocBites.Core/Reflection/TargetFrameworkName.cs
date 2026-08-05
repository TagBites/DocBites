using System;
using System.Globalization;

namespace DocBites.Reflection
{
    public static class TargetFrameworkName
    {
        public static string FromDirectory(string assemblyPath)
        {
            var directory = System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(assemblyPath));

            return !string.IsNullOrEmpty(directory)
                   && System.Text.RegularExpressions.Regex.IsMatch(directory, @"^(net|netstandard|netcoreapp|uap|sl|wp|xamarin|tizen|monoandroid|monotouch|portable)[0-9]", System.Text.RegularExpressions.RegexOptions.IgnoreCase)
                ? directory.ToLower(CultureInfo.InvariantCulture)
                : null;
        }

        public static string FromMetadata(string frameworkName)
        {
            if (string.IsNullOrEmpty(frameworkName))
                return null;

            var parts = frameworkName.Split(',');
            var identifier = parts[0].Trim();
            var version = string.Empty;

            foreach (var part in parts)
            {
                var value = part.Trim();
                if (value.StartsWith("Version=v", StringComparison.OrdinalIgnoreCase))
                    version = value.Substring("Version=v".Length);
            }

            switch (identifier)
            {
                case ".NETStandard":
                    return "netstandard" + version;

                case ".NETCoreApp":
                    return Version.TryParse(version, out var core) && core.Major < 5
                        ? "netcoreapp" + version
                        : "net" + version;

                case ".NETFramework":
                    return "net" + version.Replace(".", string.Empty);

                default:
                    return identifier.TrimStart('.').ToLower(CultureInfo.InvariantCulture) + version;
            }
        }
    }
}
