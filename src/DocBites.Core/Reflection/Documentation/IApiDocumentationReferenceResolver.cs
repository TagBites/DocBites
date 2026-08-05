namespace DocBites.Reflection
{
    public interface IApiDocumentationReferenceResolver
    {
        string Resolve(AssemblyDocumentationMemberSignature declaringMember, AssemblyDocumentationMemberSignature reference, bool withName, bool returnDefaultAddress = true);
    }
}
