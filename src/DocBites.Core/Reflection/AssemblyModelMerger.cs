using System;
using System.Collections.Generic;
using System.Linq;

namespace DocBites.Reflection
{
    public static class AssemblyModelMerger
    {
        public static IList<AssemblyModel> MergeVariants(IList<AssemblyModel> assemblies)
        {
            ArgumentNullException.ThrowIfNull(assemblies);

            var merged = new List<AssemblyModel>();

            foreach (var group in assemblies.GroupBy(x => x.AssemblyName))
                merged.Add(group.Count() == 1 ? Single(group.First()) : Merge(group.ToList()));

            return merged;
        }

        private static AssemblyModel Single(AssemblyModel assembly)
        {
            assembly.AssemblyPaths.Add(assembly.AssemblyPath);

            if (!string.IsNullOrEmpty(assembly.TargetFramework))
                assembly.Frameworks.Add(assembly.TargetFramework);

            return assembly;
        }
        private static AssemblyModel Merge(IList<AssemblyModel> variants)
        {
            var ordered = variants.OrderByDescending(x => x.Types.Count).ToList();
            var model = ordered[0];

            foreach (var variant in variants)
            {
                model.AssemblyPaths.Add(variant.AssemblyPath);

                if (!string.IsNullOrEmpty(variant.TargetFramework))
                    model.Frameworks.Add(variant.TargetFramework);
            }

            var types = new Dictionary<string, TypeModel>();
            foreach (var type in model.Types)
            {
                types.TryAdd(type.GetDocsSignatureString(), type);
                type.Frameworks = new List<string> { model.TargetFramework };
            }

            var members = new Dictionary<TypeModel, Dictionary<string, MemberModel>>();
            foreach (var type in model.Types)
            {
                var typeMembers = new Dictionary<string, MemberModel>();

                foreach (var member in type.GetAllMembers())
                {
                    member.Frameworks = new List<string> { model.TargetFramework };
                    typeMembers[member.GetDocsSignatureString()] = member;
                }

                members[type] = typeMembers;
            }

            foreach (var variant in ordered.Skip(1))
                foreach (var type in variant.Types)
                {
                    var typeSignature = type.GetDocsSignatureString();

                    if (!types.TryGetValue(typeSignature, out var target))
                    {
                        type.Frameworks = new List<string> { variant.TargetFramework };
                        foreach (var member in type.GetAllMembers())
                            member.Frameworks = new List<string> { variant.TargetFramework };

                        var addedMembers = new Dictionary<string, MemberModel>();
                        foreach (var member in type.GetAllMembers())
                            addedMembers.TryAdd(member.GetDocsSignatureString(), member);

                        model.Types.Add(type);
                        types.TryAdd(typeSignature, type);
                        members.Add(type, addedMembers);
                        continue;
                    }

                    target.Frameworks.Add(variant.TargetFramework);

                    var targetMembers = members[target];
                    foreach (var member in type.GetAllMembers())
                    {
                        var memberSignature = member.GetDocsSignatureString();

                        if (targetMembers.TryGetValue(memberSignature, out var targetMember))
                            targetMember.Frameworks.Add(variant.TargetFramework);
                        else
                        {
                            member.Frameworks = new List<string> { variant.TargetFramework };
                            member.DeclaringType = target;

                            target.AddMember(member);
                            targetMembers.Add(memberSignature, member);
                        }
                    }
                }

            // A member present everywhere carries no information, the frameworks are only kept for the rest
            foreach (var type in model.Types)
            {
                foreach (var member in type.GetAllMembers())
                    member.Frameworks = OrderOrClear(member.Frameworks, model.Frameworks);

                type.Frameworks = OrderOrClear(type.Frameworks, model.Frameworks);
            }

            return model;
        }
        private static IList<string> OrderOrClear(IList<string> frameworks, IList<string> allFrameworks)
        {
            if (frameworks == null || frameworks.Count >= allFrameworks.Count)
                return null;

            return allFrameworks.Where(frameworks.Contains).ToList();
        }
    }
}
