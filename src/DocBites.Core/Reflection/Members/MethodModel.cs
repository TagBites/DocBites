using System.Collections.Generic;

namespace DocBites.Reflection
{
    public sealed class MethodModel : MemberModel
    {
        public int Flag { get; internal set; }

        public bool IsConstructor { get => Flag.FlagGetBit(0); internal set => Flag = Flag.FlagSetBit(0, value); }
        public bool IsDestructor { get => Flag.FlagGetBit(1); internal set => Flag = Flag.FlagSetBit(1, value); }
        public bool IsGetter { get => Flag.FlagGetBit(2); internal set => Flag = Flag.FlagSetBit(2, value); }
        public bool IsSetter { get => Flag.FlagGetBit(3); internal set => Flag = Flag.FlagSetBit(3, value); }
        public bool IsAddOn { get => Flag.FlagGetBit(4); internal set => Flag = Flag.FlagSetBit(4, value); }
        public bool IsRemoveOn { get => Flag.FlagGetBit(5); internal set => Flag = Flag.FlagSetBit(5, value); }
        public bool IsExtension { get => Flag.FlagGetBit(6); internal set => Flag = Flag.FlagSetBit(6, value); }
        public bool IsNamed => !IsConstructor && !IsDestructor && !IsGetter && !IsSetter && !IsAddOn && !IsRemoveOn;

        public bool IsAbstract { get => Flag.FlagGetBit(7); internal set => Flag = Flag.FlagSetBit(7, value); }
        public bool IsVirtual { get => Flag.FlagGetBit(8); internal set => Flag = Flag.FlagSetBit(8, value); }
        public bool IsFinal { get => Flag.FlagGetBit(9); internal set => Flag = Flag.FlagSetBit(9, value); }
        public bool IsOverriding { get => Flag.FlagGetBit(10); internal set => Flag = Flag.FlagSetBit(10, value); }
        public bool IsStatic { get => Flag.FlagGetBit(11); internal set => Flag = Flag.FlagSetBit(11, value); }

        public bool CanOverride => IsVirtual && !IsFinal && (DeclaringType as TypeModel)?.IsSealed == false;

        public override ITypeReferenceModel ResultType => ReturnType;
        public ITypeReferenceModel ReturnType { get; internal set; }
        public List<GenericParameterTypeModel> GenericParameters { get; internal set; } = new List<GenericParameterTypeModel>();
        public List<ParameterModel> Parameters { get; internal set; } = new List<ParameterModel>();


        public string GetReturnTypeFriendlyName(in FriendlyNameOptions options)
        {
            var withParent = ReturnType.DeclaringType != DeclaringType.DeclaringType;
            return ReturnType.GetFriendlyName(options.SwitchWithParentName(withParent));
        }
    }
}
