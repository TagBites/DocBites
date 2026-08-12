using TagBites.IO;

namespace DocBites.Reflection
{
    public sealed class AssemblyModel
    {
        public FileLink File { get; set; }
        public IList<FileLink> Files { get; } = new List<FileLink>();

        public string AssemblyName { get; internal set; }
        public string TargetFramework { get; internal set; }
        public IList<string> Frameworks { get; } = new List<string>();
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
                    type.Examples = typeDocs.Examples;

                    LoadTypeParametersDocumentation(typeDocs.TypeParameters, type.GenericParameters);

                    // A delegate carries the parameters and the result of its Invoke method
                    if (type.GetInvokeMethod() is { } invoke)
                    {
                        invoke.Returns = typeDocs.Returns;
                        LoadParametersDocumentation(typeDocs.Parameters, invoke);
                    }
                }

                foreach (var member in type.GetMembers())
                {
                    var memberDocs = assemblyDocumentation.GetMember(member.GetDocsSignatureString());
                    if (memberDocs == null)
                        continue;

                    member.Summary = memberDocs.Summary;
                    member.Remarks = memberDocs.Remarks;
                    member.Examples = memberDocs.Examples;
                    member.Returns = memberDocs.Returns;
                    member.Exceptions = memberDocs.Exceptions;

                    if (member is MethodModel m)
                        LoadParametersDocumentation(memberDocs.Parameters, m);

                    if (member is MethodModel method)
                        LoadTypeParametersDocumentation(memberDocs.TypeParameters, method.GenericParameters);
                }
            }

            LoadInheritedDocumentation(assemblyDocumentation);
        }
        private static void LoadParametersDocumentation(IList<AssemblyDocumentationParameter> documentation, MethodModel method)
        {
            foreach (var parameterDocs in documentation)
            {
                var parameter = method.Parameters.FirstOrDefault(x => x.Name == parameterDocs.Name);

                if (parameter != null)
                    parameter.Summary = parameterDocs.Description;
            }
        }
        private void LoadInheritedDocumentation(AssemblyDocumentation assemblyDocumentation)
        {
            var types = new Dictionary<string, TypeModel>();
            foreach (var type in Types)
                types[type.Signature] = type;

            foreach (var type in Types)
            {
                if (assemblyDocumentation.GetMember(type.GetDocsSignatureString())?.InheritsFromBase == true)
                    foreach (var baseType in GetBaseTypes(type, types))
                    {
                        var docs = assemblyDocumentation.GetMember(baseType.GetDocsSignatureString());
                        if (docs == null)
                            continue;

                        if (string.IsNullOrEmpty(type.Summary))
                            type.Summary = docs.Summary;
                        if (string.IsNullOrEmpty(type.Remarks))
                            type.Remarks = docs.Remarks;

                        break;
                    }

                foreach (var member in type.GetMembers())
                {
                    if (assemblyDocumentation.GetMember(member.GetDocsSignatureString())?.InheritsFromBase != true)
                        continue;

                    foreach (var baseType in GetBaseTypes(type, types))
                    {
                        var baseMember = FindMatchingMember(baseType, member);
                        var docs = baseMember != null ? assemblyDocumentation.GetMember(baseMember.GetDocsSignatureString()) : null;
                        if (docs == null)
                            continue;

                        if (string.IsNullOrEmpty(member.Summary))
                            member.Summary = docs.Summary;
                        if (string.IsNullOrEmpty(member.Remarks))
                            member.Remarks = docs.Remarks;
                        if (string.IsNullOrEmpty(member.Examples))
                            member.Examples = docs.Examples;
                        if (string.IsNullOrEmpty(member.Returns))
                            member.Returns = docs.Returns;
                        if (member.Exceptions is not { Count: > 0 })
                            member.Exceptions = docs.Exceptions;

                        if (member is MethodModel m)
                        {
                            foreach (var pDocs in docs.Parameters)
                            {
                                var parameter = m.Parameters.FirstOrDefault(x => x.Name == pDocs.Name);
                                if (parameter != null && string.IsNullOrEmpty(parameter.Summary))
                                    parameter.Summary = pDocs.Description;
                            }

                            LoadTypeParametersDocumentation(docs.TypeParameters, m.GenericParameters);
                        }

                        break;
                    }
                }
            }
        }
        private static IEnumerable<TypeModel> GetBaseTypes(TypeModel type, IDictionary<string, TypeModel> types)
        {
            for (var baseType = Resolve(type.BaseType, types); baseType != null; baseType = Resolve(baseType.BaseType, types))
                yield return baseType;

            foreach (var item in type.Interfaces)
            {
                var interfaceType = Resolve(item.InterfaceType, types);
                if (interfaceType != null)
                    yield return interfaceType;
            }
        }
        private static TypeModel Resolve(ITypeReferenceModel type, IDictionary<string, TypeModel> types)
        {
            if (type is TypeModel model)
                return model;

            return type?.Signature != null && types.TryGetValue(type.Signature, out var resolved) ? resolved : null;
        }
        private static MemberModel FindMatchingMember(TypeModel type, MemberModel member)
        {
            foreach (var candidate in type.GetMembers())
            {
                if (candidate.GetType() != member.GetType() || candidate.Name != member.Name)
                    continue;

                if (candidate is MethodModel candidateMethod && member is MethodModel memberMethod)
                {
                    if (candidateMethod.Parameters.Count != memberMethod.Parameters.Count)
                        continue;

                    if (candidateMethod.Parameters.Where((x, i) => x.ParameterType.Signature != memberMethod.Parameters[i].ParameterType.Signature).Any())
                        continue;
                }

                return candidate;
            }

            return null;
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
