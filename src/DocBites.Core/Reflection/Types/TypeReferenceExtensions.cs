namespace DocBites.Reflection
{
    public static class TypeReferenceExtensions
    {
        extension(ITypeReferenceModel type)
        {
            public bool IsSystemObjectType()
            {
                return !type.IsGenericParameter
                       && !type.IsSpecializedType
                       && type.Namespace == "System"
                       && type.Name == "Object";
            }
            public bool IsSystemNullable()
            {
                return type.Namespace == "System"
                       && type.Name == "Nullable`1"
                       && type.Arguments.Count == 1;
            }
            public bool IsSystemValueTuple()
            {
                return type.Namespace == "System"
                       && type.Name.StartsWith("ValueTuple`")
                       && type.Arguments.Count > 0;
            }
            public string GetAlias(CodeLanguage? language = null)
            {
                var provider = CodeLanguageProvider.GetByName(language);
                return provider.GetAlias(type);
            }
        }
        extension(TypeModel type)
        {
            public string GetFriendlyName(CodeLanguage? language = null) => GetFriendlyName(type, FriendlyNameOptions.Normal, language);
            public string GetFriendlyName(in FriendlyNameOptions options, CodeLanguage? language = null) => GetFriendlyName((ITypeReferenceModel)type, options, language);
        }
        extension(ITypeReferenceModel type)
        {
            public string GetFriendlyName(CodeLanguage? language = null) => GetFriendlyName(type, FriendlyNameOptions.Normal, language);
            public string GetFriendlyName(in FriendlyNameOptions options, CodeLanguage? language = null)
            {
                var provider = CodeLanguageProvider.GetByName(language);
                return provider.GetTypeFriendlyName(type, options);
            }
            public string GetFriendlyNamespace(bool useParentNamespaceIfNotFound = true, CodeLanguage? language = null)
            {
                var provider = CodeLanguageProvider.GetByName(language);

                while (type != null)
                {
                    if (!string.IsNullOrEmpty(type.Namespace) || !useParentNamespaceIfNotFound)
                        return provider.GetTypeNamespace(type);

                    type = type.DeclaringType;
                }

                return null;
            }
            internal IEnumerable<ITypeReferenceModel> GetLocalArguments()
            {
                foreach (var argument in type.Arguments)
                {
                    if (argument.IsGenericParameter)
                    {
                        var found = false;
                        for (var i = type.DeclaringType; i != null; i = i.DeclaringType)
                            if (type.DeclaringType?.Arguments.Any(x => x.Name == argument.Name) == true)
                            {
                                found = true;
                                break;
                            }

                        if (found)
                            continue;
                    }

                    yield return argument;
                }
            }
        }
    }
}
