using System.Text;

namespace DocBites.Reflection
{
    public static class MemberModelExtensions
    {
        extension(MemberModel member)
        {
            public string GetFriendlyName(CodeLanguage? language = null) => GetFriendlyName(member, FriendlyNameOptions.Normal, language);
            public string GetFriendlyName(in FriendlyNameOptions options, CodeLanguage? language = null)
            {
                if (member is TypeModel t)
                    return t.GetFriendlyName(options, language);

                if (member is MethodModel m)
                {
                    var sb = new StringBuilder();

                    if (m.IsConstructor && m.DeclaringType != null)
                    {
                        var name = m.DeclaringType.Name;

                        var index = name.IndexOf('`');
                        sb.Append(index > 0 ? name[..index] : name);
                    }
                    else if (OperatorNames.TryGetSymbol(m.Name, out var symbol))
                    {
                        sb.Append("operator ");
                        sb.Append(symbol);
                    }
                    else if (OperatorNames.IsConversion(m.Name))
                    {
                        sb.Append(m.Name == "op_Implicit" ? "implicit operator " : "explicit operator ");
                        sb.Append(m.ReturnType.GetFriendlyName(options, language));
                    }
                    else
                        sb.Append(m.Name);

                    if (m.GenericParameters.Count > 0)
                    {
                        sb.Append('<');
                        for (var i = 0; i < m.GenericParameters.Count; i++)
                        {
                            if (i > 0)
                                sb.Append(", ");

                            sb.Append(m.GenericParameters[i].Name);
                        }
                        sb.Append('>');
                    }

                    sb.Append('(');
                    for (var i = 0; i < m.Parameters.Count; i++)
                    {
                        if (i > 0)
                            sb.Append(", ");

                        var parameter = m.Parameters[i];
                        var name = parameter.ParameterType.GetFriendlyName(options, language);

                        if (name.EndsWith("&"))
                        {
                            sb.Append(parameter.IsOut ? "out " : parameter.IsIn ? "in " : "ref ");
                            name = name[..^1];
                        }

                        sb.Append(name);
                    }
                    sb.Append(')');

                    return sb.ToString();
                }

                return member.Name;
            }
            public string GetResultFriendlyName(CodeLanguage? language = null) => GetResultFriendlyName(member, FriendlyNameOptions.Normal, language);
            public string GetResultFriendlyName(in FriendlyNameOptions options, CodeLanguage? language = null)
            {
                return member.ResultType.GetFriendlyName(options.SwitchWithParentName(member.DeclaringType, member.ResultType), language);
            }
            public string GetFriendlySignature(CodeLanguage? language = null)
            {
                return GetFriendlySignature(member, MemberFriendlySignatureOptions.WithoutNamespaces, language);
            }
            public string GetFriendlySignature(in MemberFriendlySignatureOptions options, CodeLanguage? language = null)
            {
                var provider = CodeLanguageProvider.GetByName(language);
                return provider.GetMemberFriendlySignature(member, options);
            }
        }
    }
}
