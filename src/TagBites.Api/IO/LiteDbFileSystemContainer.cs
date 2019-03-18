using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LiteDB;

namespace TagBites.IO
{
    public class LiteDbFileSystemContainer : IFileSystemContainer
    {
        private LiteDatabase Database { get; set; }

        public LiteDbFileSystemContainer(string databaseFileName)
        {
            Database = new LiteDatabase(new ConnectionString() { Filename = databaseFileName });
        }
        public LiteDbFileSystemContainer(LiteDB.LiteDatabase database)
        {
            if (database == null)
                throw new ArgumentNullException(nameof(database));

            Database = database;
        }


        public Task WriteFileAsync(string fileName, Stream stream)
        {
            return Task.Run(() => Database.FileStorage.Upload(fileName, fileName, stream));
        }
        public Stream ReadFile(string fileName)
        {
            var ms = new MemoryStream();
            Database.FileStorage.Download(fileName, ms);
            ms.Seek(0, SeekOrigin.Begin);
            return ms;
        }

        public void Dispose()
        {
            if (Database != null)
            {
                try
                {
                    Database.Shrink();
                    Database?.Dispose();
                }
                finally
                {
                    Database = null;
                }
            }
        }
    }
}
