using System.Collections.Generic;
using System.Linq;

namespace DocBites.Reflection
{
    public static class TypeReferenceExtensions
    {
        public static bool IsSystemObjectType(this ITypeReferenceModel type)
        {
            return !type.IsGenericParameter
                   && !type.IsSpecializedType
                   && type.Namespace == "System"
                   && type.Name == "Object";
        }
        public static bool IsSystemNullable(this ITypeReferenceModel type)
        {
            return type.Namespace == "System"
                   && type.Name == "Nullable`1"
                   && type.Arguments.Count == 1;
        }
        public static bool IsSystemValueTuple(this ITypeReferenceModel type)
        {
            return type.Namespace == "System"
                   && type.Name.StartsWith("ValueTuple`")
                   && type.Arguments.Count > 0;
        }

        public static string GetAlias(this ITypeReferenceModel type, CodeLanguage? language = null)
        {
            var provider = CodeLanguageProvider.GetByName(language);
            return provider.GetAlias(type);
        }
        public static string GetFriendlyName(this TypeModel type, CodeLanguage? language = null) => GetFriendlyName(type, FriendlyNameOptions.Normal, language);
        public static string GetFriendlyName(this TypeModel type, in FriendlyNameOptions options, CodeLanguage? language = null) => GetFriendlyName((ITypeReferenceModel)type, options, language);
        public static string GetFriendlyName(this ITypeReferenceModel type, CodeLanguage? language = null) => GetFriendlyName(type, FriendlyNameOptions.Normal, language);
        public static string GetFriendlyName(this ITypeReferenceModel type, in FriendlyNameOptions options, CodeLanguage? language = null)
        {
            var provider = CodeLanguageProvider.GetByName(language);
            return provider.GetTypeFriendlyName(type, options);
        }

        public static string GetFriendlyNamespace(this ITypeReferenceModel type, bool useParentNamespaceIfNotFound = true, CodeLanguage? language = null)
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

        internal static IEnumerable<ITypeReferenceModel> GetLocalArguments(this ITypeReferenceModel type)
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
