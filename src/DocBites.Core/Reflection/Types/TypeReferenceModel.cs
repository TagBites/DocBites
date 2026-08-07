namespace DocBites.Reflection
{
    public abstract class TypeReferenceModel(string name) : ITypeReferenceModel
    {
        public static readonly ITypeReferenceModel[] EmptyTypes = [];

        public string Signature => field ??= TypeManager.GetSignature(this);

        public virtual bool IsSpecializedType => false;
        public virtual bool IsGenericParameter => false;

        public virtual ITypeReferenceModel DeclaringType => null;
        public virtual AssemblyReferenceModel Assembly => null;
        public virtual string Namespace => null;
        public string Name { get; } = name;

        public virtual IList<ITypeReferenceModel> Arguments => EmptyTypes;


        public override string ToString() => this.GetFriendlyName();
    }
}
