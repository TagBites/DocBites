using System.Text.RegularExpressions;
using TagBites.IO;
using TagBites.IO.Zip;

namespace DocBites.Nuget
{
    /// <summary>
    /// Assemblies of a package. Disposing removes the archive file of a downloaded one.
    /// </summary>
    public sealed class NugetPackage : IDisposable
    {
        private const string LibraryDirectory = "lib";

        private readonly string _fileName;
        private readonly bool _ownsFile;
        private FileSystem _archive;

        public string Id { get; }
        public string Version { get; }

        public bool IsDisposed { get; private set; }

        internal NugetPackage(string id, string version, string fileName, bool ownsFile = true)
        {
            Id = id;
            Version = version;
            _fileName = fileName;
            _ownsFile = ownsFile;
            _archive = ZipFileSystem.Create(fileName);
        }


        public static NugetPackage Open(string fileName)
        {
            ArgumentNullException.ThrowIfNull(fileName);

            if (!File.Exists(fileName))
                throw new NugetPackageException(NugetPackageErrorType.PackageNotFound, $"Package {fileName} does not exist.");

            var name = Path.GetFileNameWithoutExtension(fileName);
            var version = Regex.Match(name, @"\.(\d+\.\d+.*)$");

            return new NugetPackage(
                version.Success ? name[..^(version.Groups[1].Length + 1)] : name,
                version.Success ? version.Groups[1].Value : null,
                fileName,
                false);
        }

        public IList<FileLink> GetLibraries()
        {
            ThrowIfDisposed();

            var libraries = _archive.GetDirectory(LibraryDirectory)
                .GetFiles("*.dll", true)
                .OrderBy(x => x.FullName, StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (libraries.Count == 0)
                throw new NugetPackageException(NugetPackageErrorType.NoAssemblies, $"Package {Id} {Version} contains no assembly under lib.");

            return libraries;
        }

        public void Dispose()
        {
            if (IsDisposed)
                return;

            IsDisposed = true;

            try
            {
                _archive.Dispose();
                _archive = null;
            }
            finally
            {
                if (_ownsFile)
                    File.Delete(_fileName);
            }
        }
        private void ThrowIfDisposed()
        {
            if (IsDisposed)
                throw new ObjectDisposedException(null);
        }

        public override string ToString() => $"{Id} {Version}";
    }
}
