namespace TagBites.Reflection
{
    public readonly struct MemberFriendlySignatureOptions
    {
        public static readonly MemberFriendlySignatureOptions Name = new MemberFriendlySignatureOptions(false, false, FriendlyNameOptions.Normal);
        public static readonly MemberFriendlySignatureOptions Full = new MemberFriendlySignatureOptions(true, true, FriendlyNameOptions.Full);

        public bool IncludeDeclaration { get; }
        public bool IncludeMemberResultType { get; }

        public FriendlyNameOptions TypeNameOptions { get; }

        public MemberFriendlySignatureOptions(bool includeDeclaration, bool includeMemberResultType, FriendlyNameOptions typeNameOptions)
        {
            IncludeDeclaration = includeDeclaration;
            IncludeMemberResultType = includeMemberResultType;
            TypeNameOptions = typeNameOptions;
        }
    }
}
