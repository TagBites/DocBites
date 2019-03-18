using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TagBites.IO
{
    public class FakeFileSystemContainer : IFileSystemContainer
    {
        public string RootDirectory { get; }

        public FakeFileSystemContainer(string rootDirectory)
        {
            RootDirectory = rootDirectory;
        }


        public async Task WriteFileAsync(string fileName, Stream stream)
        {
            var path = Path.Combine(RootDirectory, fileName);
            var directory = Path.GetDirectoryName(path);

            // ReSharper disable once AssignNullToNotNullAttribute
            Directory.CreateDirectory(directory);

            using (var fileStream = new FileStream(path, FileMode.Create, FileAccess.Write))
                await stream.CopyToAsync(fileStream).ConfigureAwait(false);
        }
        public Stream ReadFile(string fileName)
        {
            var path = Path.Combine(RootDirectory, fileName);

            return File.OpenRead(path);
        }

        void IDisposable.Dispose() { }
    }
}
