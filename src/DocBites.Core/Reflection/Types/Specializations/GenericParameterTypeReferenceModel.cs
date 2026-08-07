namespace DocBites.Reflection
{
    public class GenericParameterTypeReferenceModel(string name, bool isMethodGenericParameter, int position) : TypeReferenceModel(name)
    {
        public override bool IsGenericParameter => true;

        public bool IsMethodGenericParameter { get; } = isMethodGenericParameter;
        public int Position { get; } = position;
    }
}
