namespace DocBites.Reflection
{
    public class PointerTypeReferenceModel : SpecializedTypeReferenceModel
    {
        public override bool IsPointer => true;

        internal PointerTypeReferenceModel(ITypeReferenceModel element, string specializedType)
            : base(element, specializedType)
        { }
    }
}
