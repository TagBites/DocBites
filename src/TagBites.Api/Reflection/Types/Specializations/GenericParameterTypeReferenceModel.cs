namespace TagBites.Reflection
{
    public class GenericParameterTypeReferenceModel : TypeReferenceModel
    {
        public override bool IsGenericParameter => true;

        public bool IsMethodGenericParameter { get; }
        public int Position { get; }

        public GenericParameterTypeReferenceModel(string name, bool isMethodGenericParameter, int position)
            : base(name)
        {
            IsMethodGenericParameter = isMethodGenericParameter;
            Position = position;
        }
    }
}
