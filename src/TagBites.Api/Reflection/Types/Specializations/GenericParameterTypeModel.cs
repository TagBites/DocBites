namespace TagBites.Reflection
{
    public sealed class GenericParameterTypeModel : GenericParameterTypeReferenceModel
    {
        public string Summary { get; internal set; }

        public GenericParameterTypeModel(string name, bool isMethodGenericParameter, int position)
            : base(name, isMethodGenericParameter, position)
        { }


        public override string ToString() => Name;
    }
}
