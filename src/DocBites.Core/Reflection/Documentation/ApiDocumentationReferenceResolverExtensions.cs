namespace DocBites.Reflection
{
    public static class ApiDocumentationReferenceResolverExtensions
    {
        public static string GetUrl(this IApiDocumentationReferenceResolver resolver, ITypeReferenceModel type)
        {
            if (type.IsSpecializedType)
                type = ((SpecializedTypeReferenceModel)type).Element;

            if (AssemblyDocumentationMemberSignature.TryParse(TypeManager.GetDocsSignature(type), out var signature))
                return resolver.Resolve(null, signature, false, true);

            return null;
        }
    }
}
