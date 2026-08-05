using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace DocBites.Reflection
{
    public class AssemblyDocumentationMember
    {
        public AssemblyDocumentationMemberSignature Signature { get; internal set; }
        public string Summary { get; internal set; }
        public string Remarks { get; internal set; }
        public string Examples { get; internal set; }
        public string Returns { get; internal set; }
        public IList<AssemblyDocumentationParameter> Parameters { get; internal set; }
        public IList<AssemblyDocumentationParameter> TypeParameters { get; internal set; }
        public IList<AssemblyDocumentationException> Exceptions { get; internal set; }
        public string InheritFrom { get; internal set; }
        public bool InheritsFromBase { get; internal set; }


        public override string ToString() => Signature.ToString();
    }
}
