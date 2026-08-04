using System;
using System.Collections.Generic;
using System.Linq;

namespace TagBites.Reflection
{
    public sealed class AssemblyModel
    {
        public string AssemblyPath { get; set; }
        public IList<string> AssemblyPaths { get; } = new List<string>();

        public string AssemblyName { get; internal set; }
        public string TargetFramework { get; internal set; }
        public IList<string> Frameworks { get; } = new List<string>();
        public string Version { get; internal set; }
        public string FullVersion { get; internal set; }
        public string PublicKeyToken { get; internal set; }
        public string Culture { get; internal set; }
        public string ProcessorArchitecture { get; internal set; }

        public bool InGac { get; set; }
        public bool IsFasade { get; set; }

        public IList<TypeModel> Types { get; } = new List<TypeModel>();


        public void LoadDocumentation(AssemblyDocumentation assemblyDocumentation)
        {
            if (assemblyDocumentation == null)
                throw new ArgumentNullException(nameof(assemblyDocumentation));
            if (assemblyDocumentation.AssemblyName != AssemblyName)
                throw new ArgumentException("The documentation is for a different assembly.", nameof(assemblyDocumentation));

            foreach (var type in Types)
            {
                // Documentation of several target framework variants is loaded one after another, an empty entry must not erase what is set
                var typeDocs = assemblyDocumentation.GetMember(type.GetDocsSignatureString());
                if (typeDocs != null)
                {
                    type.Summary = typeDocs.Summary;
                    type.Remarks = typeDocs.Remarks;

                    LoadTypeParametersDocumentation(typeDocs.TypeParameters, type.GenericParameters);
                }

                foreach (var member in type.GetMembers())
                {
                    var memberDocs = assemblyDocumentation.GetMember(member.GetDocsSignatureString());
                    if (memberDocs == null)
                        continue;

                    member.Summary = memberDocs.Summary;
                    member.Remarks = memberDocs.Remarks;
                    member.Exceptions = memberDocs.Exceptions;

                    if (memberDocs.Parameters.Count > 0 && member is MethodModel m)
                    {
                        foreach (var pDocs in memberDocs.Parameters)
                        {
                            var docs = pDocs;
                            var p = m.Parameters.FirstOrDefault(x => x.Name == docs.Name);

                            if (p != null)
                                p.Summary = pDocs.Description;
                        }
                    }

                    if (member is MethodModel method)
                        LoadTypeParametersDocumentation(memberDocs.TypeParameters, method.GenericParameters);
                }
            }
        }

        private static void LoadTypeParametersDocumentation(IList<AssemblyDocumentationParameter> docs, IList<GenericParameterTypeModel> parameters)
        {
            if (docs == null || docs.Count == 0)
                return;

            foreach (var doc in docs)
            {
                var parameter = parameters.FirstOrDefault(x => x.Name == doc.Name);
                if (parameter != null)
                    parameter.Summary = doc.Description;
            }
        }

        public override string ToString() => AssemblyName;
    }
}
