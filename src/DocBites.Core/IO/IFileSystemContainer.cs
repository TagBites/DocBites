using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DocBites.IO
{
    public interface IFileSystemContainer : IDisposable
    {
        Task WriteFileAsync(string fileName, Stream stream);
        Stream ReadFile(string fileName);
    }
}
