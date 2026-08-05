using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DocBites.IO
{
    public class ZipFileSystemContainer : IFileSystemContainer
    {
        private ZipArchive Container { get; set; }

        public ZipFileSystemContainer(string fileName)
        {
            Container = new ZipArchive(File.Create(fileName), ZipArchiveMode.Create, false, Encoding.UTF8);
        }


        public async Task WriteFileAsync(string fileName, Stream stream)
        {
            var entry = Container.CreateEntry(fileName, CompressionLevel.Fastest);
            using (var entryStream = entry.Open())
                await stream.CopyToAsync(entryStream);
        }
        public Stream ReadFile(string fileName)
        {
            var entry = Container.GetEntry(fileName);
            return entry.Open();
        }
        public void Dispose()
        {
            if (Container != null)
            {
                try
                {
                    Container?.Dispose();
                }
                finally
                {
                    Container = null;
                }
            }
        }
    }
}
