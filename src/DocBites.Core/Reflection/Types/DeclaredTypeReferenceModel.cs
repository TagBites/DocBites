using System.Collections.Generic;

namespace DocBites.Reflection
{
    public class DeclaredTypeReferenceModel : TypeReferenceModel
    {
        public override ITypeReferenceModel DeclaringType { get; }
        public override AssemblyReferenceModel Assembly { get; }
        public override string Namespace { get; }

        public override IList<ITypeReferenceModel> Arguments { get; }

        internal DeclaredTypeReferenceModel(ITypeReferenceModel declaringType, AssemblyReferenceModel assembly, string ns, string name, IList<ITypeReferenceModel> arguments)
            : base(name)
        {
            DeclaringType = declaringType;
            Assembly = assembly;
            Namespace = ns;

            Arguments = arguments ?? EmptyTypes;
        }
    }
}
