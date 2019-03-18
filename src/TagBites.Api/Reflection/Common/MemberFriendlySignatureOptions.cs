namespace TagBites.Reflection
{
    public readonly struct MemberFriendlySignatureOptions
    {
        public static readonly MemberFriendlySignatureOptions WithoutNamespaces = new MemberFriendlySignatureOptions(true, true, true, FriendlyNameOptions.Normal);
        public static readonly MemberFriendlySignatureOptions Full = new MemberFriendlySignatureOptions(true, true, true, FriendlyNameOptions.Full);

        public bool IncludeDeclaration { get; }
        public bool IncludeMemberResultType { get; }
        public bool IncludeParametersNames { get; }

        public FriendlyNameOptions TypeNameOptions { get; }

        public MemberFriendlySignatureOptions(bool includeDeclaration, bool includeMemberResultType, bool includeParametersNames, FriendlyNameOptions typeNameOptions)
        {
            IncludeDeclaration = includeDeclaration;
            IncludeMemberResultType = includeMemberResultType;
            IncludeParametersNames = includeParametersNames;
            TypeNameOptions = typeNameOptions;
        }
    }
}
