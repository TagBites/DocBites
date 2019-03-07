namespace TagBites.Reflection
{
    public readonly struct FriendlyNameOptions
    {
        public static readonly FriendlyNameOptions Normal = new FriendlyNameOptions(false, true, true, true);
        public static readonly FriendlyNameOptions Full = new FriendlyNameOptions(true, true, true, true);

        public bool WithNamespaces { get; }
        public bool WithAliases { get; }
        public bool WithCSharpFeatures { get; }
        public bool WithParentName { get; }

        public FriendlyNameOptions(bool withNamespaces, bool withAliases, bool withCSharpFeatures, bool withParentName)
        {
            WithNamespaces = withNamespaces;
            WithAliases = withAliases;
            WithCSharpFeatures = withCSharpFeatures;
            WithParentName = withParentName;
        }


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
