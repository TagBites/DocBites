namespace TagBites.Reflection
{
    public static class MemberModelExtensions
    {
        public static string GetResultFriendlyName(this MemberModel member, CodeLanguage? language = null) => GetResultFriendlyName(member, FriendlyNameOptions.Normal, language);
        public static string GetResultFriendlyName(this MemberModel member, in FriendlyNameOptions options, CodeLanguage? language = null)
        {
            return member.ResultType.GetFriendlyName(options.SwitchWithParentName(member.DeclaringType, member.ResultType), language);
        }

        public static string GetFriendlySignature(this MemberModel member, CodeLanguage? language = null)
        {
            return GetFriendlySignature(member, MemberFriendlySignatureOptions.Name, language);
        }
        public static string GetFriendlySignature(this MemberModel member, in MemberFriendlySignatureOptions options, CodeLanguage? language = null)
        {
            var provider = CodeLanguageProvider.GetByName(language);
            return provider.GetMemberFriendlySignature(member, options);
        }
    }
}
