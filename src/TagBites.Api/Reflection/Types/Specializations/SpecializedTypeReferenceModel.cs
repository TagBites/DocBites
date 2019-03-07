namespace TagBites.Reflection
{
    public abstract class SpecializedTypeReferenceModel : TypeReferenceModel
    {
        public override bool IsSpecializedType => true;
        public virtual bool IsPointer => false;
        public virtual bool IsByReference => false;
        public virtual bool IsArray => false;

        public ITypeReferenceModel Element { get; }
        public override ITypeReferenceModel DeclaringType => Element.DeclaringType;
        public override AssemblyReferenceModel Assembly => Element.Assembly;
        public override string Namespace => Element.Namespace;

        public string SpecializedType { get; }

        internal SpecializedTypeReferenceModel(ITypeReferenceModel element, string specializedType)
            : base(element.Name + specializedType)
        {
            Element = element;
            SpecializedType = specializedType;
        }
    }
}
