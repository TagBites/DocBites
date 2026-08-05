using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace TagBites.Reflection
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
                foreach (var path in item.AssemblyPaths.Count > 0 ? item.AssemblyPaths : new[] { item.AssemblyPath })
                {
                    var xmlFile = Path.ChangeExtension(path, ".xml");
                    if (!File.Exists(xmlFile))
                        continue;

                    var assemblyDocs = new AssemblyDocumentation();
                    assemblyDocs.ReferenceResolver = referenceResolver;
                    assemblyDocs.Load(xmlFile);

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
