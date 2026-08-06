using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TagBites.IO;
using TagBites.IO.Zip;

namespace DocBites.Nuget
{
    /// <summary>
    /// Assemblies of a downloaded package. Disposing removes the archive file.
    /// </summary>
    public sealed class NugetPackage : IDisposable
    {
        private const string LibraryDirectory = "lib";

        private readonly string _fileName;
        private FileSystem _archive;

        public string Id { get; }
        public string Version { get; }

        public bool IsDisposed { get; private set; }

        internal NugetPackage(string id, string version, string fileName)
        {
            Id = id;
            Version = version;
            _fileName = fileName;
            _archive = ZipFileSystem.Create(fileName);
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
