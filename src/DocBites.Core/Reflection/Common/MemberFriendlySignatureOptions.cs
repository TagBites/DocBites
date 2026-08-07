namespace DocBites.Reflection
{
    public readonly struct MemberFriendlySignatureOptions(bool includeDeclaration, bool includeMemberResultType, bool includeParametersNames, FriendlyNameOptions typeNameOptions)
    {
        public static readonly MemberFriendlySignatureOptions WithoutNamespaces = new(true, true, true, FriendlyNameOptions.Normal);
        public static readonly MemberFriendlySignatureOptions Full = new(true, true, true, FriendlyNameOptions.Full);

        public bool IncludeDeclaration { get; } = includeDeclaration;
        public bool IncludeMemberResultType { get; } = includeMemberResultType;
        public bool IncludeParametersNames { get; } = includeParametersNames;

        public FriendlyNameOptions TypeNameOptions { get; } = typeNameOptions;
    }
}
