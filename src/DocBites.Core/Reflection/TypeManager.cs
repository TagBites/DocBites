using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Mono.Cecil;

namespace DocBites.Reflection
{
    internal class TypeManager
    {
        private readonly Dictionary<TypeReference, string> _qualifiedTypeNames = new Dictionary<TypeReference, string>();
        private readonly Dictionary<string, ITypeReferenceModel> _types = new Dictionary<string, ITypeReferenceModel>();
        private readonly Dictionary<string, AssemblyReferenceModel> _assemblies = new Dictionary<string, AssemblyReferenceModel>();


        public AssemblyReferenceModel ResolveAssembly(string assemblyName)
        {
            assemblyName = assemblyName.Trim();
            if (string.IsNullOrEmpty(assemblyName))
                return null;

            if (_assemblies.TryGetValue(assemblyName, out var assembly))
                return assembly;

            var parts = assemblyName.Split(',');
            var name = parts[0].Trim();
            var version = parts.Length > 1 ? parts[1].Replace("Version=", "").Trim() : null;

            assembly = new AssemblyReferenceModel(name, version);
            _assemblies.Add(assemblyName, assembly);

            return assembly;
        }
        public AssemblyReferenceModel ResolveAssembly(TypeReference type)
        {
            var sb = new StringBuilder();
            sb.Append(type.Scope.Name);

            if (type.Scope is AssemblyNameReference anr)
            {
                sb.Append(", Version=");
                sb.Append(anr.Version);
            }
            else if (type.Module.Assembly is AssemblyDefinition a)
            {
                sb.Append(", Version=");
                sb.Append(a.Name.Version);
            }

            return ResolveAssembly(sb.ToString());
        }

        public string GetSignature(TypeReference type)
        {
            if (_qualifiedTypeNames.TryGetValue(type, out var qualifiedTypeName))
                return qualifiedTypeName;

            var sourceType = type;
            var sb = new StringBuilder();

            // Pointer
            TypeReference old;
            var suffix = string.Empty;

            do
            {
                old = type;

                if (type.IsOptionalModifier || type.IsRequiredModifier)
                    type = type.GetElementType();

                if (type.IsPointer)
                {
                    suffix += "*";
                    type = ((PointerType)type).ElementType;
                }
                if (type.IsByReference)
                {
                    suffix += "&";
                    type = ((ByReferenceType)type).ElementType;
                }
                if (type.IsArray)
                {
                    var at = (ArrayType)type;
                    suffix += "[";
                    for (var i = 0; i < at.Dimensions.Count; i++)
                    {
                        if (i > 0)
                            suffix += ",";
                        if (at.Dimensions[i].LowerBound.HasValue && (at.Dimensions[i].LowerBound.Value != 0 || at.Dimensions[i].UpperBound.HasValue))
                            suffix += at.Dimensions[i].LowerBound.Value + "...";
                        if (at.Dimensions[i].UpperBound.HasValue)
                            suffix += at.Dimensions[i].UpperBound.Value;
                    }
                    suffix += "]";
                    type = at.ElementType;
                }
            } while (old != type);

            // Parameter
            if (type.IsGenericParameter)
            {
                sb.Append('$');
                sb.Append(type.Name);

                sb.Append('`');
                if (type.DeclaringType == null)
                    sb.Append('`');
                sb.Append(((GenericParameter)type).Position);

                sb.Append(suffix);
            }
            // Standard
            else
            {
                // Declaring type
                for (var i = type.DeclaringType; i != null; i = i.DeclaringType)
                {
                    sb.Insert(0, '/');
                    sb.Insert(0, i.Name);

                    if (!string.IsNullOrEmpty(i.Namespace))
                    {
                        sb.Insert(0, '.');
                        sb.Insert(0, i.Namespace);
                    }
                }

                // Namespace . Name
                if (!string.IsNullOrEmpty(type.Namespace))
                {
                    sb.Append(type.Namespace);
                    sb.Append('.');
                }

                sb.Append(type.Name);

                // Generic Arguments
                if (type.IsGenericInstance)
                {
                    sb.Append('<');

                    var git = (GenericInstanceType)type;
                    for (var i = 0; i < git.GenericArguments.Count; i++)
                    {
                        if (i > 0)
                            sb.Append(',');

                        sb.Append('[');
                        sb.Append(GetSignature(git.GenericArguments[i]));
                        sb.Append(']');
                    }

                    sb.Append('>');
                }
                else if (type.HasGenericParameters)
                {
                    sb.Append('<');

                    for (var i = 0; i < type.GenericParameters.Count; i++)
                    {
                        if (i > 0)
                            sb.Append(',');

                        sb.Append('[');
                        sb.Append(GetSignature(type.GenericParameters[i]));
                        sb.Append(']');
                    }

                    sb.Append('>');
                }

                // Pointer suffix
                sb.Append(suffix);

                // Assembly
                var assembly = ResolveAssembly(type);
                if (assembly != null)
                {
                    sb.Append(", ");
                    sb.Append(assembly);
                }
            }

            // Result
            qualifiedTypeName = sb.ToString();

            _qualifiedTypeNames.Add(sourceType, qualifiedTypeName);
            return qualifiedTypeName;
        }
        public ITypeReferenceModel ResolveType(TypeReference type)
        {
            return ResolveType(GetSignature(type));
        }
        public ITypeReferenceModel ResolveType(string typeSignature)
        {
            if (_types.TryGetValue(typeSignature, out var typeModel))
                return typeModel;

            var text = typeSignature;
            List<ITypeReferenceModel> arguments = null;
            var argumentsInclude = 0;

            // Parameters
            var i = text.IndexOf('<');
            if (i > 0)
            {
                arguments = new List<ITypeReferenceModel>();
                var last = text.LastIndexOf('>');
                var level = 0;
                var start = 0;

                for (var j = i + 1; j < last; j++)
                {
                    if (text[j] == '[')
                    {
                        if (level++ == 0)
                            start = j;
                    }
                    else if (text[j] == ']' && --level == 0)
                    {
                        var childName = text.Substring(start + 1, j - start - 1);
                        var child = ResolveType(childName);
                        arguments.Add(child);
                    }
                }

                text = text.Remove(i, last - i + 1);
            }

            // Assembly
            string assembly = null;

            i = text.IndexOf(',', Math.Max(0, text.IndexOf(']')));
            if (i > 0)
            {
                assembly = i > 0 ? text.Substring(i + 1).Trim() : null;
                text = text.Remove(i);
            }

            // Name
            foreach (var part in text.Split('/'))
            {
                var name = part;

                // Generic
                var argumentCount = 0;

                i = name.IndexOf('`');
                if (i > 0)
                {
                    argumentCount = 0;

                    while (++i < name.Length && char.IsDigit(name[i]))
                        argumentCount = argumentCount * 10 + (name[i] - '0');
                }

                // Pointer
                List<string> specializedType = null;

                name = name.Trim();
                while (name.EndsWith("*") || name.EndsWith("&") || name.EndsWith("]"))
                {
                    if (specializedType == null)
                        specializedType = new List<string>(2);

                    if (name.EndsWith("]"))
                    {
                        i = name.LastIndexOf('[');
                        specializedType.Add(name.Substring(i));
                        name = name.Substring(0, i);
                    }
                    else
                    {
                        specializedType.Add(name.Substring(name.Length - 1, 1));
                        name = name.Substring(0, name.Length - 1);
                    }
                }

                // Namespace
                string ns = null;

                i = name.LastIndexOf('.');
                if (i > 0)
                {
                    ns = name.Substring(0, i);
                    name = name.Substring(i + 1);
                }

                // Generic parameter
                var isGenericParameter = false;
                var isMethodGenericParameter = false;
                var genericParameterPosition = 0;

                // Unspeakable compiler generated names contain '<', the generic strip above can leave an empty part
                if (name.Length == 0)
                    continue;

                if (name[0] == '$')
                {
                    isGenericParameter = true;
                    name = name.Substring(1);

                    var idx = name.IndexOf('`');
                    name = name.Remove(idx, 1);

                    if (name[idx] == '`')
                    {
                        isMethodGenericParameter = true;
                        name = name.Remove(idx, 1);
                    }

                    genericParameterPosition = int.Parse(name.Substring(idx));
                    name = name.Substring(0, idx);
                }

                if (name.EndsWith(")"))
                    ;

                // Is generic
                if (isGenericParameter)
                    typeModel = new GenericParameterTypeReferenceModel(name, isMethodGenericParameter, genericParameterPosition);
                else
                {
                    var assemblyModel = !string.IsNullOrEmpty(assembly)
                        ? ResolveAssembly(assembly)
                        : null;

                    typeModel = new DeclaredTypeReferenceModel(
                        typeModel,
                        assemblyModel,
                        ns,
                        name,
                        argumentCount > 0 ? arguments.Take(argumentCount + argumentsInclude).ToList().AsReadOnly() : null);
                    typeModel = TryRegister(typeModel);

                    argumentsInclude += argumentCount;
                }

                // Specialized type
                if (specializedType != null)
                    foreach (var st in specializedType)
                    {
                        switch (st)
                        {
                            case "*":
                                typeModel = new PointerTypeReferenceModel(typeModel, st);
                                break;

                            case "&":
                                typeModel = new ByRefTypeReferenceModel(typeModel, st);
                                break;

                            default:
                                {
                                    if (st.EndsWith("]"))
                                        typeModel = new ArrayTypeReferenceModel(typeModel, st);
                                    else
                                        throw new NotSupportedException($"Not supported specialized type signature ({st}).");
                                    break;
                                }
                        }

                        typeModel = TryRegister(typeModel);
                    }
            }

            // Result
            //if (typeModel.Signature != typeSignature)
            //    throw new NotSupportedException($"Not supported type signature ({typeSignature}).");

            return typeModel;
        }
        private ITypeReferenceModel TryRegister(ITypeReferenceModel model)
        {
            if (_types.TryGetValue(model.Signature, out var existing))
                model = existing;
            else
                _types.Add(model.Signature, model);

            return model;
        }
        public void Register(TypeModel model)
        {
            if (_types.ContainsKey(model.Signature))
                _types.Remove(model.Signature);

            _types.Add(model.Signature, model);
        }

        public static string GetSignature(ITypeReferenceModel model)
        {
            var sb = new StringBuilder();

            // Pointer
            var suffix = string.Empty;
            while (model.IsSpecializedType)
            {
                var st = (SpecializedTypeReferenceModel)model;
                suffix = st.SpecializedType + suffix;
                model = st.Element;
            }

            // Parameter
            if (model.IsGenericParameter)
            {
                sb.Append('$');
                sb.Append(model.Name);

                sb.Append('`');
                if (((GenericParameterTypeReferenceModel)model).IsMethodGenericParameter)
                    sb.Append('`');
                sb.Append(((GenericParameterTypeReferenceModel)model).Position);

                sb.Append(suffix);
            }
            // Standard
            else
            {
                // Declaring type
                for (var i = model.DeclaringType; i != null; i = i.DeclaringType)
                {
                    sb.Insert(0, '/');
                    sb.Insert(0, i.Name);

                    if (!string.IsNullOrEmpty(i.Namespace))
                    {
                        sb.Insert(0, '.');
                        sb.Insert(0, i.Namespace);
                    }
                }

                // Namespace . Name
                if (!string.IsNullOrEmpty(model.Namespace))
                {
                    sb.Append(model.Namespace);
                    sb.Append('.');
                }

                sb.Append(model.Name);

                // Generic Arguments
                {
                    var arguments = model.Arguments.AsEnumerable();
                    //for (var i = model.DeclaringType; i != null; i = i.DeclaringType)
                    //    arguments = i.Arguments.Concat(arguments);

                    var isFirst = true;
                    foreach (var argument in arguments)
                    {
                        sb.Append(isFirst ? '<' : ',');

                        sb.Append('[');
                        sb.Append(argument.Signature);
                        sb.Append(']');

                        isFirst = false;
                    }

                    if (!isFirst)
                        sb.Append('>');
                }

                // Pointer suffix
                sb.Append(suffix);

                // Assembly
                if (model.Assembly != null)
                {
                    sb.Append(", ");
                    sb.Append(model.Assembly);
                }
            }

            // Result
            return sb.ToString();
        }

        public static string GetDocsSignature(MemberModel definition)
        {
            if (definition is TypeModel t)
                return GetDocsSignatureType(t);

            if (definition is FieldModel f)
                return GetDocsSignatureField(f);

            if (definition is EventModel e)
                return GetDocsSignatureEvent(e);

            if (definition is PropertyModel p)
                return GetDocsSignatureProperty(p);

            if (definition is MethodModel m)
                return GetDocsSignatureMethod(m);

            throw new NotSupportedException();
        }
        public static string GetDocsSignature(ITypeReferenceModel reference) => "T:" + GetDocsSignatureTypeReference(reference);
        private static string GetDocsSignatureType(TypeModel definition) => "T:" + GetDocsSignatureTypeReference(definition);
        private static string GetDocsSignatureEvent(EventModel definition) => $"E:{GetDocsSignatureTypeReference(definition.DeclaringType)}.{definition.Name}";
        private static string GetDocsSignatureField(FieldModel definition) => $"F:{GetDocsSignatureTypeReference(definition.DeclaringType)}.{definition.Name}";
        private static string GetDocsSignatureProperty(PropertyModel definition)
        {
            var name = definition.Parameters.Count == 0
                ? definition.Name
                : "Item(" + string.Join(",", definition.Parameters.Select(x => GetDocsSignatureTypeReference(x.ParameterType, true))) + ")";

            return $"P:{GetDocsSignatureTypeReference(definition.DeclaringType)}.{name}";
        }
        private static string GetDocsSignatureMethod(MethodModel definition)
        {
            var name = definition.IsConstructor
                ? "#ctor"
                : definition.Name;
            var genericSuffix = definition.GenericParameters.Count > 0 ? "``" + definition.GenericParameters.Count : string.Empty;
            var parametersTypes = definition.Parameters.Count > 0
                ? $"({string.Join(",", definition.Parameters.Select(x => GetDocsSignatureTypeReference(x.ParameterType, true)))})"
                : string.Empty;

            // Conversion operators differ by their result only, the documentation identifier tells them apart by it
            var resultType = OperatorNames.IsConversion(definition.Name)
                ? "~" + GetDocsSignatureTypeReference(definition.ReturnType, true)
                : string.Empty;

            return $"M:{GetDocsSignatureTypeReference(definition.DeclaringType)}.{name}{genericSuffix}{parametersTypes}{resultType}";
        }
        private static string GetDocsSignatureTypeReference(ITypeReferenceModel definition, bool isParameter = false)
        {
            if (definition.IsSpecializedType)
            {
                var sd = (SpecializedTypeReferenceModel)definition;
                if (sd.IsArray)
                {
                    var at = (ArrayTypeReferenceModel)sd;
                    var array = "[" + string.Join(",", at.Dimensions.Select(x => $"{x.From}:{x.To}")) + "]";
                    if (array == "[0:]")
                        array = "[]";

                    return GetDocsSignatureTypeReference(sd.Element, isParameter) + array;
                }

                if (sd.IsByReference)
                    return GetDocsSignatureTypeReference(sd.Element, isParameter) + "@";

                return GetDocsSignatureTypeReference(sd.Element, isParameter) + sd.SpecializedType;
            }

            if (definition.IsGenericParameter)
            {
                var p = (GenericParameterTypeReferenceModel)definition;
                return (p.IsMethodGenericParameter ? "``" : "`") + p.Position;
            }

            var parent = string.Empty;
            var fullName = !string.IsNullOrEmpty(definition.Namespace)
                ? definition.Namespace + "." + definition.Name
                : definition.Name;
            var parameters = string.Empty;

            if (definition.DeclaringType != null)
                parent = GetDocsSignatureTypeReference(definition.DeclaringType, isParameter) + ".";

            if (definition.Arguments.Count > 0 && isParameter)
            {
                var idx = fullName.IndexOf('`');
                if (idx > 0)
                    fullName = fullName.Substring(0, idx);

                parameters = $"{{{string.Join(",", definition.GetLocalArguments().Select(x => GetDocsSignatureTypeReference(x, true)))}}}";
            }

            return $"{parent}{fullName}{parameters}";
        }
    }
}
