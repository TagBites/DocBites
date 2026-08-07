using System.ComponentModel;

namespace DocBites.Reflection
{
    [Flags]
    public enum MemberAccess
    {
        Private = 0,
        ProtectedPrivate = 1,
        Internal = 2,
        Protected = 3,
        ProtectedInternal = 4,
        Public = 5
    }

    public abstract class MemberModel
    {
        public string Signature { get; internal set; }

        public virtual MemberAccess Access { get; internal set; }

        public ITypeReferenceModel DeclaringType { get; internal set; }
        public abstract ITypeReferenceModel ResultType { get; }
        public string Name { get; internal set; }

        public IList<string> Frameworks { get; internal set; }

        public EditorBrowsableState Browsable { get; internal set; }
        public bool IsObsolete { get; internal set; }
        public string ObsoleteMessage { get; internal set; }

        public string Summary { get; internal set; }
        public string Examples { get; internal set; }
        public string Remarks { get; internal set; }
        public string Returns { get; internal set; }
        public IList<AssemblyDocumentationException> Exceptions { get; internal set; }


        public string GetDocsSignatureString() => TypeManager.GetDocsSignature(this);
        public AssemblyDocumentationMemberSignature GetDocsSignature()
        {
            AssemblyDocumentationMemberSignature.TryParse(GetDocsSignatureString(), out var s);
            return s;
        }

        public override string ToString() => Signature;
    }
}
