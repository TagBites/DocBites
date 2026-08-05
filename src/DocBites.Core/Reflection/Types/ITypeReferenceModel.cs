using System.Collections.Generic;

namespace DocBites.Reflection
{
    public interface ITypeReferenceModel
    {
        string Signature { get; }

        bool IsGenericParameter { get; }
        bool IsSpecializedType { get; }

        ITypeReferenceModel DeclaringType { get; }
        AssemblyReferenceModel Assembly { get; }
        string Namespace { get; }
        string Name { get; }

        IList<ITypeReferenceModel> Arguments { get; }
    }
}
