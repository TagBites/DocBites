using System.Collections.Generic;

namespace TagBites.Reflection
{
    public sealed class AssemblyModel
    {
        public string AssemblyPath { get; set; }

        public string AssemblyName { get; set; }
        public string Version { get; set; }
        public string PublicKeyToken { get; set; }
        public string Culture { get; set; }
        public string ProcessorArchitecture { get; set; }

        public bool InGac { get; set; }
        public bool IsFasade { get; set; }

        public IList<TypeModel> Types { get; } = new List<TypeModel>();


        public override string ToString() => AssemblyName;
    }
}
