using DocBites.Utils;

namespace DocBites.Reflection
{
    public sealed class ParameterModel
    {
        public int Flag { get; internal set; }

        public bool IsOptional { get => Flag.FlagGetBit(0); internal set => Flag = Flag.FlagSetBit(0, value); }
        public bool IsIn { get => Flag.FlagGetBit(1); internal set => Flag = Flag.FlagSetBit(1, value); }
        public bool IsOut { get => Flag.FlagGetBit(2); internal set => Flag = Flag.FlagSetBit(2, value); }
        public bool IsRef { get => Flag.FlagGetBit(3); internal set => Flag = Flag.FlagSetBit(3, value); }
        public bool IsGenericParameter { get => Flag.FlagGetBit(4); internal set => Flag = Flag.FlagSetBit(4, value); }

        public string Name { get; internal set; }
        public string Summary { get; internal set; }
        public ITypeReferenceModel ParameterType { get; internal set; }


        public override string ToString() => Name;
    }
}
