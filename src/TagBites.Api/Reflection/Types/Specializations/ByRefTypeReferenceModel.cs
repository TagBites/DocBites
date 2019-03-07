namespace TagBites.Reflection
{
    public class ByRefTypeReferenceModel : SpecializedTypeReferenceModel
    {
        public override bool IsByReference => true;

        internal ByRefTypeReferenceModel(ITypeReferenceModel element, string specializedType)
            : base(element, specializedType)
        { }
    }
}
