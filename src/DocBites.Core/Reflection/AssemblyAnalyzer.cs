using System.ComponentModel;
using DocBites.Utils;
using Microsoft.Extensions.FileSystemGlobbing;
using Microsoft.Extensions.FileSystemGlobbing.Abstractions;
using Mono.Cecil;
using TagBites.IO;

namespace DocBites.Reflection
{
    public class AssemblyAnalyzer
    {
        private static readonly char[] s_wildcards = ['*', '?'];

        private readonly TypeManager _typeManager = new();

        public MemberAccess MinimalAccess { get; set; } = MemberAccess.Protected;
        public ReferenceAssemblyResolver References { get; set; } = new();


        public AssemblyModel Analyze(string fileName)
        {
            ArgumentNullException.ThrowIfNull(fileName);

            return Analyze(FileSystem.Local.GetFile(fileName));
        }
        public AssemblyModel Analyze(FileLink file)
        {
            ArgumentNullException.ThrowIfNull(file);

            // Cecil reads the assembly back and forth, which an archive entry stream does not allow
            using var content = new MemoryStream();
            file.Read(content);
            content.Position = 0;

            var assembly = Analyze(content);
            assembly.File = file;
            assembly.TargetFramework ??= TargetFrameworkName.FromDirectory(file.FullName);
            return assembly;
        }
        public AssemblyModel Analyze(Stream stream)
        {
            ArgumentNullException.ThrowIfNull(stream);

            // The analysis materializes the whole model, the definition only keeps the stream open
            using var definition = AssemblyDefinition.ReadAssembly(stream, new ReaderParameters { AssemblyResolver = References });

            return Analyze(definition);
        }
        private AssemblyModel Analyze(AssemblyDefinition assembly)
        {
            var mainModule = assembly.MainModule;
            var types = CollectionHelper.GetRecursive(mainModule.Types, x => x.NestedTypes);

            var model = new AssemblyModel
            {
                AssemblyName = assembly.Name.Name,
                TargetFramework = TargetFrameworkName.FromMetadata(assembly.CustomAttributes
                    .FirstOrDefault(x => x.AttributeType.FullName == "System.Runtime.Versioning.TargetFrameworkAttribute")?
                    .ConstructorArguments[0].Value as string)
            };

            foreach (var type in types)
            {
                // Microsoft.Xml.Serialization.GeneratedAssembly
                if (type.Namespace?.StartsWith("Microsoft.Xml.Serialization.GeneratedAssembly") == true)
                    continue;

                // Native classes
                if (type.CustomAttributes.Any(x => x.AttributeType.FullName == "System.Runtime.CompilerServices.NativeCppClassAttribute"))
                    continue;

                // Compiler generated types with unspeakable names, not all of them carry the CompilerGenerated attribute
                if (type.Name.StartsWith("<"))
                    continue;

                // Polyfill types compiled into the assembly, e.g. nullable attributes for older targets.
                // An assembly of the System namespace declares its own types there, and those stay.
                if (IsForeignSystemNamespace(GetNamespace(type), model.AssemblyName))
                    continue;

                // Auto generated
                if (type.CustomAttributes.Any(x => x.AttributeType.FullName == "System.Runtime.CompilerServices.CompilerGeneratedAttribute")
                    && type.CustomAttributes.All(x => x.AttributeType.FullName != "System.CodeDom.Compiler.GeneratedCodeAttribute"))
                {
                    continue;
                }

                // msclr
                if (type.FullName.StartsWith("msclr."))
                    continue;

                var m = GetType(type);
                if (m != null)
                    model.Types.Add(m);
            }

            Resolve(model);
            return model;
        }
        private void Resolve(AssemblyModel model)
        {
            foreach (var type in model.Types)
            {
                if (type.DeclaringType != null && !(type.DeclaringType is TypeModel))
                    type.DeclaringType = model.Types.FirstOrDefault(x => x.Signature == type.DeclaringType.Signature) ?? type.DeclaringType;

                foreach (var member in type.GetAllMembers())
                    member.DeclaringType = type;
            }
        }

        private TypeModel GetType(TypeDefinition definition)
        {
            var access = GetAccess(definition);
            if (access < MinimalAccess)
                return null;

            var model = new TypeModel();
            FillMember(model, definition);

            model.Access = access;
            model.Kind = GetTypeKind(definition);
            model.IsAbstract = definition.IsAbstract;
            model.IsSealed = definition.IsSealed;

            model.Namespace = definition.Namespace;

            model.BaseType = definition.BaseType != null ? GetTypeReference(definition.BaseType) : null;
            foreach (var ifc in definition.Interfaces)
            {
                var interfaceModel = new TypeInterfaceModel() { InterfaceType = GetTypeReference(ifc.InterfaceType) };
                model.Interfaces.Add(interfaceModel);
            }

            foreach (var parameter in definition.GenericParameters)
            {
                var found = false;
                var position = parameter.Position;

                for (var i = definition.DeclaringType; i != null; i = i.DeclaringType)
                {
                    position -= definition.GenericParameters.Count;

                    if (!found)
                        found = i.GenericParameters.Any(x => x.Name == parameter.Name);
                }

                if (!found)
                    model.GenericParameters.Add(GetGenericParameter(parameter, false, position));
            }

            // Assembly
            lock (_typeManager)
                model.Assembly = _typeManager.ResolveAssembly(definition);

            // Signatures
            model.Signature = TypeManager.GetSignature(model);

            lock (_typeManager)
                _typeManager.Register(model);

            // Members
            foreach (var member in definition.Events.OrderBy(x => x.Name))
            {
                var m = GetEvent(member);
                if (m != null)
                    model.Events.Add(m);
            }

            foreach (var member in definition.Fields.OrderBy(x => x.Name))
            {
                var m = GetField(member);
                if (m != null)
                    model.Fields.Add(m);
            }

            foreach (var member in definition.Properties.OrderBy(x => x.Name))
            {
                var m = GetProperty(member);
                if (m != null)
                    model.Properties.Add(m);
            }

            foreach (var member in definition.Methods.OrderBy(x => x.Name))
            {
                var m = GetMethod(member);
                if (m != null)
                    model.Methods.Add(m);
            }

            return model;
        }
        private EventModel GetEvent(EventDefinition definition)
        {
            var addMethod = definition.AddMethod != null ? GetMethod(definition.AddMethod) : null;
            var removeMethod = definition.RemoveMethod != null ? GetMethod(definition.RemoveMethod) : null;

            if (addMethod == null && removeMethod == null)
                return null;

            var model = new EventModel();
            FillMember(model, definition);

            model.EventType = GetTypeReference(definition.EventType);
            model.AddMethod = addMethod;
            model.RemoveMethod = removeMethod;

            return model;
        }
        private FieldModel GetField(FieldDefinition definition)
        {
            if (definition.DeclaringType.IsEnum && definition.IsRuntimeSpecialName)
                return null;

            var access = GetAccess(definition);
            if (access < MinimalAccess)
                return null;

            var model = new FieldModel();
            FillMember(model, definition);

            model.Access = access;
            model.FieldType = GetTypeReference(definition.FieldType);

            // Enum constants are stored in the metadata Constant table, InitialValue holds only RVA mapped data
            if (definition.DeclaringType?.IsEnum == true && definition.HasConstant)
                model.EnumInitialValue = definition.Constant is ulong value ? unchecked((long)value) : Convert.ToInt64(definition.Constant);

            return model;
        }
        private PropertyModel GetProperty(PropertyDefinition definition)
        {
            var getMethod = definition.GetMethod != null ? GetMethod(definition.GetMethod) : null;
            var setMethod = definition.SetMethod != null ? GetMethod(definition.SetMethod) : null;

            if (getMethod == null && setMethod == null)
                return null;

            var model = new PropertyModel();
            FillMember(model, definition);

            model.PropertyType = GetTypeReference(definition.PropertyType);
            model.GetMethod = getMethod;
            model.SetMethod = setMethod;

            foreach (var parameter in definition.Parameters)
                model.Parameters.Add(GetParameter(parameter));

            return model;
        }
        private MethodModel GetMethod(MethodDefinition definition)
        {
            var access = GetAccess(definition);
            if (access < MinimalAccess)
                return null;

            var model = new MethodModel();
            FillMember(model, definition);

            if (model.Name == "Finalize" && definition.IsVirtual && definition.IsFamily && definition.ReturnType.FullName == "System.Void" && definition.Parameters.Count == 0)
                model.IsDestructor = true;

            model.IsConstructor = definition.IsConstructor;
            model.IsGetter = definition.IsGetter;
            model.IsSetter = definition.IsSetter;
            model.IsAddOn = definition.IsAddOn;
            model.IsRemoveOn = definition.IsRemoveOn;
            model.IsExtension = definition.CustomAttributes.Any(x => x.AttributeType.FullName == "System.Runtime.CompilerServices.ExtensionAttribute");

            model.IsAbstract = definition.IsAbstract;
            model.IsVirtual = definition.IsVirtual;
            model.IsFinal = definition.IsFinal;
            model.IsStatic = definition.IsStatic;
            model.IsOverriding = definition.Overrides.Count > 0;

            model.Access = access;
            model.ReturnType = GetTypeReference(definition.ReturnType);

            // Parameters
            foreach (var parameter in definition.Parameters)
                model.Parameters.Add(GetParameter(parameter));

            foreach (var parameter in definition.GenericParameters)
                model.GenericParameters.Add(GetGenericParameter(parameter, true, parameter.Position));

            return model;
        }
        private ParameterModel GetParameter(ParameterDefinition definition)
        {
            var model = new ParameterModel();

            model.Name = definition.Name;
            model.ParameterType = GetTypeReference(definition.ParameterType);

            model.IsOptional = definition.IsOptional;
            model.IsIn = definition.IsIn;
            model.IsOut = definition.IsOut;
            model.IsRef = definition.ParameterType.IsByReference;
            model.IsGenericParameter = definition.ParameterType.IsGenericParameter;

            return model;
        }
        private GenericParameterTypeModel GetGenericParameter(GenericParameter definition, bool isMethodGenericParameter, int position)
        {
            var model = new GenericParameterTypeModel(definition.Name, isMethodGenericParameter, position);
            return model;
        }
        private ITypeReferenceModel GetTypeReference(TypeReference type)
        {
            lock (_typeManager)
                return _typeManager.ResolveType(type);
        }
        private void FillMember(MemberModel model, IMemberDefinition definition)
        {
            model.Signature = definition.FullName;
            model.Name = definition.Name;
            model.DeclaringType = definition.DeclaringType != null ? GetTypeReference(definition.DeclaringType) : null;
            model.Browsable = GetBrowsableState(definition);

            var obsolete = definition.CustomAttributes.FirstOrDefault(x => x.AttributeType.FullName == "System.ObsoleteAttribute");
            model.IsObsolete = obsolete != null;
            model.ObsoleteMessage = obsolete?.ConstructorArguments.FirstOrDefault().Value as string;
        }
        private static EditorBrowsableState GetBrowsableState(ICustomAttributeProvider definition)
        {
            var attribute = definition.CustomAttributes.FirstOrDefault(x => x.AttributeType.FullName == "System.ComponentModel.EditorBrowsableAttribute");

            return attribute != null && attribute.ConstructorArguments.Count > 0
                ? (EditorBrowsableState)Convert.ToInt32(attribute.ConstructorArguments[0].Value)
                : EditorBrowsableState.Always;
        }

        public static TypeKind GetTypeKind(TypeDefinition definition)
        {
            if (definition.IsEnum)
                return TypeKind.Enum;
            if (definition.IsValueType)
                return TypeKind.ValueType;
            if (definition.BaseType?.FullName is "System.MulticastDelegate" or "System.Delegate")
                return TypeKind.Delegate;
            if (definition.IsClass)
                return TypeKind.Class;
            if (definition.IsInterface)
                return TypeKind.Interface;

            throw new NotSupportedException($"Unknown kind of type {definition.FullName}.");
        }
        private static string GetNamespace(TypeDefinition definition)
        {
            while (definition.DeclaringType != null)
                definition = definition.DeclaringType;

            return definition.Namespace;
        }
        internal static bool IsForeignSystemNamespace(string space, string assemblyName)
        {
            if (space != "System" && space?.StartsWith("System.", StringComparison.Ordinal) != true)
                return false;

            return space != assemblyName && !space.StartsWith(assemblyName + ".", StringComparison.Ordinal);
        }

        private static MemberAccess GetAccess(TypeDefinition definition)
        {
            var access = GetAccessCore(definition);

            for (var declaringType = definition.DeclaringType; declaringType != null && access > MemberAccess.Private; declaringType = declaringType.DeclaringType)
            {
                var declaringAccess = GetAccessCore(declaringType);
                if (declaringAccess < access)
                    access = declaringAccess;
            }

            return access;
        }
        private static MemberAccess GetAccessCore(TypeDefinition definition)
        {
            if (definition.IsPublic)
                return MemberAccess.Public;

            if (definition.IsNested)
            {
                if (definition.IsNestedPublic)
                    return MemberAccess.Public;

                if (definition.IsNestedFamilyAndAssembly)
                    return MemberAccess.ProtectedPrivate;

                if (definition.IsNestedFamilyOrAssembly)
                    return MemberAccess.ProtectedInternal;

                if (definition.IsNestedFamily)
                    return MemberAccess.Protected;

                if (definition.IsNestedAssembly)
                    return MemberAccess.Internal;
            }

            return MemberAccess.Private;
        }
        private static MemberAccess GetAccess(FieldDefinition definition)
        {
            if (definition.IsPublic)
                return MemberAccess.Public;

            if (definition.IsFamilyAndAssembly)
                return MemberAccess.ProtectedPrivate;

            if (definition.IsFamilyOrAssembly)
                return MemberAccess.ProtectedInternal;

            if (definition.IsFamily)
                return MemberAccess.Protected;

            if (definition.IsAssembly)
                return MemberAccess.Internal;

            return MemberAccess.Private;
        }
        private static MemberAccess GetAccess(MethodDefinition definition)
        {
            if (definition.IsPublic)
                return MemberAccess.Public;

            if (definition.IsFamilyAndAssembly)
                return MemberAccess.ProtectedPrivate;

            if (definition.IsFamilyOrAssembly)
                return MemberAccess.ProtectedInternal;

            if (definition.IsFamily)
                return MemberAccess.Protected;

            if (definition.IsAssembly)
                return MemberAccess.Internal;

            return MemberAccess.Private;
        }

        private static string GetDocsSignature(TypeDefinition definition) => $"T:{definition.FullName}";
        private static string GetDocsSignature(EventDefinition definition) => $"E:{definition.DeclaringType.FullName}.{definition.Name}";
        private static string GetDocsSignature(FieldDefinition definition) => $"F:{definition.DeclaringType.FullName}.{definition.Name}";
        private static string GetDocSignature(ParameterDefinition definition) => GetDocSignature(definition.ParameterType);
        private static string GetDocsSignature(PropertyDefinition definition)
        {
            var name = definition.Parameters.Count == 0
                ? definition.Name
                : "Item(" + string.Join(",", definition.Parameters.Select(GetDocSignature)) + ")";

            return $"P:{definition.DeclaringType.FullName}.{name}";
        }
        private static string GetDocsSignature(MethodDefinition definition)
        {
            var name = definition.IsConstructor
                ? "#ctor"
                : definition.Name;
            var genericSuffix = definition.GenericParameters.Count > 0 ? "``" + definition.GenericParameters.Count : string.Empty;
            var parametersTypes = definition.Parameters.Count > 0
                ? $"({string.Join(",", definition.Parameters.Select(GetDocSignature))})"
                : string.Empty;

            return $"M:{definition.DeclaringType.FullName}.{name}{genericSuffix}{parametersTypes}";
        }
        private static string GetDocSignature(TypeReference definition)
        {
            if (definition.IsPointer)
                return GetDocSignature(definition.GetElementType()) + "*";

            if (definition.IsByReference)
                return GetDocSignature(definition.GetElementType()) + "@";

            if (definition.IsGenericParameter)
            {
                var p = (GenericParameter)definition;
                return (p.DeclaringType != null ? "`" : "``") + p.Position;
            }

            if (definition is GenericInstanceType gti)
            {
                var fullName = !string.IsNullOrEmpty(definition.Namespace)
                    ? definition.Namespace + "." + definition.Name
                    : definition.Name;
                var idx = fullName.IndexOf('`');
                if (idx > 0)
                    fullName = fullName[..idx];

                return $"{fullName}{{{string.Join(",", gti.GenericArguments.Select(GetDocSignature))}}}";
            }

            return $"{definition.FullName}";
        }

        public static IList<AssemblyModel> LoadAssemblies(IEnumerable<string> sources, MemberAccess minimalAccess = MemberAccess.Protected, ReferenceAssemblyResolver references = null)
        {
            ArgumentNullException.ThrowIfNull(sources);

            return LoadAssemblies(ResolveFiles(sources), minimalAccess, references);
        }
        public static IList<AssemblyModel> LoadAssemblies(IEnumerable<FileLink> files, MemberAccess minimalAccess = MemberAccess.Protected, ReferenceAssemblyResolver references = null)
        {
            ArgumentNullException.ThrowIfNull(files);

            var allFiles = files.ToList();
            var assemblies = new List<AssemblyModel>();
            var analyzer = new AssemblyAnalyzer { MinimalAccess = minimalAccess };

            if (references != null)
                analyzer.References = references;

            Parallel.ForEach(allFiles, file =>
            {
                var assembly = analyzer.Analyze(file);

                lock (assemblies)
                    assemblies.Add(assembly);

                ConsoleLog.WriteLine("Done {0} {1} (loaded types: {2})", assembly.AssemblyName, assembly.TargetFramework, assembly.Types.Count);
            });

            return AssemblyModelMerger.MergeVariants([.. assemblies.OrderBy(x => allFiles.IndexOf(x.File))]);
        }
        public static IList<FileLink> ResolveFiles(IEnumerable<string> sources) => [.. ResolvePaths(sources).Select(FileSystem.Local.GetFile)];
        private static List<string> ResolvePaths(IEnumerable<string> sources)
        {
            var files = new List<string>();
            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var source in sources)
            {
                var matches = source.IndexOfAny(s_wildcards) < 0
                    ? [Path.GetFullPath(source)]
                    : ResolvePattern(source);

                foreach (var file in matches)
                    if (visited.Add(file))
                        files.Add(file);
            }

            return files;
        }
        private static IEnumerable<string> ResolvePattern(string pattern)
        {
            var separators = new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar };
            var segments = pattern.Split(separators);
            var fixedSegments = segments.TakeWhile(x => x.IndexOfAny(s_wildcards) < 0).ToList();

            var root = Path.GetFullPath(fixedSegments.Count > 0 ? string.Join(Path.DirectorySeparatorChar.ToString(), fixedSegments) : ".");
            if (!Directory.Exists(root))
                throw new FileNotFoundException($"Pattern \"{pattern}\" matches no file.", pattern);

            var matcher = new Matcher();
            matcher.AddInclude(string.Join("/", segments.Skip(fixedSegments.Count)));

            var result = matcher.Execute(new DirectoryInfoWrapper(new DirectoryInfo(root)));
            if (!result.HasMatches)
                throw new FileNotFoundException($"Pattern \"{pattern}\" matches no file.", pattern);

            return result.Files
                .Select(x => Path.GetFullPath(Path.Combine(root, x.Path)))
                .OrderBy(x => x, StringComparer.OrdinalIgnoreCase);
        }
    }
}
