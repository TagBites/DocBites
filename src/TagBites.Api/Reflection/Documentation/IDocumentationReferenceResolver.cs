using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace TagBites.Reflection
{
    public interface IDocumentationReferenceResolver
    {
        string Resolve(AssemblyDocumentationMemberSignature declaringMember, AssemblyDocumentationMemberSignature reference, bool withName);
    }
}
