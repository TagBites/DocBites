using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TagBites.IO;

namespace DocBites.Reflection
{
    public sealed class ProductModel
    {
        public string Name { get; set; }
        public string Version { get; set; }

        public IList<AssemblyModel> Assemblies { get; } = new List<AssemblyModel>();


        public void LoadDocumentation(ApiDocumentationReferenceResolver referenceResolver)
        {
            Parallel.ForEach(Assemblies, item =>
            {
                foreach (var file in item.Files.Count > 0 ? item.Files : new[] { item.File })
                {
                    var documentationFile = file.Parent.GetFile(file.NameWithoutExtension + ".xml");
                    if (!documentationFile.Exists)
                        continue;

                    var assemblyDocs = new AssemblyDocumentation();
                    assemblyDocs.ReferenceResolver = referenceResolver;

                    using (var stream = documentationFile.OpenRead())
                        assemblyDocs.Load(stream);

                    if (assemblyDocs.AssemblyName == item.AssemblyName)
                        item.LoadDocumentation(assemblyDocs);
                }
            });
        }

        public IEnumerable<TypeModel> GetTypes() => Assemblies.SelectMany(x => x.Types).ToList();

        public override string ToString()
        {
            return $"{Name} v. {Version}";
        }
    }
}
