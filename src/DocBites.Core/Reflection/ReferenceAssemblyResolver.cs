using Mono.Cecil;

namespace DocBites.Reflection
{
    public sealed class ReferenceAssemblyResolver : DefaultAssemblyResolver
    {
        private readonly Dictionary<string, AssemblyDefinition> _assemblies = new(StringComparer.OrdinalIgnoreCase);

        // One resolver serves every assembly of the run, and they are analyzed in parallel
        private readonly Lock _lock = new();

        public void Add(Stream assembly)
        {
            ArgumentNullException.ThrowIfNull(assembly);

            lock (_lock)
            {
                var definition = AssemblyDefinition.ReadAssembly(assembly, new ReaderParameters { AssemblyResolver = this });
                _assemblies[definition.Name.Name] = definition;
            }
        }

        public override AssemblyDefinition Resolve(AssemblyNameReference name)
        {
            lock (_lock)
            {
                if (_assemblies.TryGetValue(name.Name, out var assembly))
                    return assembly;

                try
                {
                    return base.Resolve(name);
                }
                catch (AssemblyResolutionException)
                {
                    return null;
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            lock (_lock)
            {
                foreach (var assembly in _assemblies.Values)
                    assembly.Dispose();

                _assemblies.Clear();
            }

            base.Dispose(disposing);
        }
    }
}
