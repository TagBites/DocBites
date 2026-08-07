namespace DocBites.Reflection
{
    public sealed class GenericParameterTypeModel(string name, bool isMethodGenericParameter, int position) : GenericParameterTypeReferenceModel(name, isMethodGenericParameter, position)
    {
        public string Summary { get; internal set; }


        public override string ToString() => Name;
    }
}
