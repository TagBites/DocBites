namespace DocBites.Reflection
{
    public readonly struct FriendlyNameOptions(bool withNamespaces, bool withAliases, bool withCSharpFeatures, bool withParentName)
    {
        public static readonly FriendlyNameOptions Normal = new(false, true, true, true);
        public static readonly FriendlyNameOptions Full = new(true, true, true, true);

        public bool WithNamespaces { get; } = withNamespaces;
        public bool WithAliases { get; } = withAliases;
        public bool WithCSharpFeatures { get; } = withCSharpFeatures;
        public bool WithParentName { get; } = withParentName;


        public FriendlyNameOptions SwitchWithParentName(ITypeReferenceModel scopeType, ITypeReferenceModel type)
        {
            var withParent = type.DeclaringType != scopeType.DeclaringType;
            return SwitchWithParentName(withParent);
        }
        public FriendlyNameOptions SwitchWithParentName(bool withParentType)
        {
            if (WithParentName == withParentType)
                return this;

            return new FriendlyNameOptions(WithNamespaces, WithAliases, WithCSharpFeatures, withParentType);
        }
    }
}
