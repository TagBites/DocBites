namespace DocBites.Reflection
{
    public sealed class FieldModel : MemberModel
    {
        public override ITypeReferenceModel ResultType => FieldType;
        public ITypeReferenceModel FieldType { get; internal set; }
        public long EnumInitialValue { get; internal set; }
    }
}
