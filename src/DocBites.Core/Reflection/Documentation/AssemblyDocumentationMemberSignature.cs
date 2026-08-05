using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace DocBites.Reflection
{
    public class AssemblyDocumentationMemberSignature
    {
        private readonly byte _typeGenericParametersCount;
        private readonly byte _memberGenericParametersCount;
        private IList<string> _genericParameterNames;

        public AssemblyDocumentationMemberKind Kind => (AssemblyDocumentationMemberKind)Signature[0];

        public string Signature { get; }
        public string SignatureWithoutKind => Signature.Substring(2);

        public string Namespace
        {
            get
            {
                var index = FullTypeName.LastIndexOf('.');
                if (index > 0)
                    return FullTypeName.Substring(0, index);

                return null;
            }
        }

        public string FullTypeName { get; }
        public string FullInvokableTypeName
        {
            get
            {
                var name = FullTypeName;
                if (_typeGenericParametersCount == 0)
                    return name;

                name = name.Substring(0, name.IndexOf('`')) + "<";

                for (var i = 0; i < _typeGenericParametersCount; i++)
                {
                    if (i > 0)
                        name += ",";

                    name += GetGenericParameterName(i);
                }

                return name + ">";
            }
        }
        public string TypeName
        {
            get
            {
                var name = FullTypeName;
                var index = name.LastIndexOf('.');
                if (index > 0)
                    return name.Substring(index + 1);

                return name;
            }
        }
        public string InvokableTypeName
        {
            get
            {
                var name = FullInvokableTypeName;
                var index = name.LastIndexOf('.');
                if (index > 0)
                    return name.Substring(index + 1);

                return name;
            }
        }

        public string FullMemberName => Kind == AssemblyDocumentationMemberKind.Type ? FullTypeName : $"{FullTypeName}.{MemberName}";
        public string FullInvokableMemberName => Kind == AssemblyDocumentationMemberKind.Type ? FullInvokableTypeName : $"{FullInvokableTypeName}.{InvokableMemberName}";
        public string MemberName { get; }
        public string InvokableMemberName
        {
            get
            {
                var name = MemberName;
                if (_memberGenericParametersCount == 0)
                {
                    if (name == "#ctor")
                        name = TypeName;

                    return name;
                }

                name = name.Substring(0, name.IndexOf('`'));
                if (name == "#ctor")
                    name = TypeName;

                name += "<";

                for (var i = 0; i < _memberGenericParametersCount; i++)
                {
                    if (i > 0)
                        name += ",";

                    name += GetGenericParameterName(_typeGenericParametersCount + i);
                }

                return name + ">";
            }
        }

        public string InvokableParameters
        {
            get
            {
                if (Kind != AssemblyDocumentationMemberKind.Method)
                    return null;

                var text = SignatureWithoutKind;
                var index = text.IndexOf('(');
                if (index < 0)
                    return text + "()";

                text = text.Substring(index)
                    .Replace('{', '<')
                    .Replace('}', '>');

                for (var i = text.IndexOf('`'); i >= 0 && i + 1 < text.Length; i = text.IndexOf('`', i + 1))
                {
                    var end = i + 1;
                    var number = 0;
                    var isMember = text[end] == '`';

                    if (isMember)
                        ++end;

                    while (end < text.Length && char.IsDigit(text[end]))
                    {
                        number = number * 10 + (text[end] - '0');
                        ++end;
                    }

                    if (isMember)
                        number += _typeGenericParametersCount;

                    text = text.Substring(0, i) + GetGenericParameterName(number) + text.Substring(end);
                }

                return text;
            }
        }
        public string FullInvokable => FullInvokableMemberName + (InvokableParameters ?? string.Empty);

        private AssemblyDocumentationMemberSignature(string signature, string fullTypeName, string memberName, byte typeGenericParametersCount, byte memberGenericParametersCount)
        {
            Signature = signature;
            FullTypeName = fullTypeName;
            MemberName = memberName;

            _typeGenericParametersCount = typeGenericParametersCount;
            _memberGenericParametersCount = memberGenericParametersCount;
        }


        internal void SetGenericParameterNames(IList<string> names) => _genericParameterNames = names;
        private string GetGenericParameterName(int index)
        {
            if (_genericParameterNames != null && index < _genericParameterNames.Count)
                return _genericParameterNames[index];

            return _typeGenericParametersCount + _memberGenericParametersCount > 1
                ? "T" + (index + 1)
                : "T";
        }

        public string GetMinimalInvokable(AssemblyDocumentationMemberSignature context)
        {
            var parameters = ShortenParameters(InvokableParameters ?? string.Empty);

            if (context != null && context.FullTypeName == FullTypeName && Kind != AssemblyDocumentationMemberKind.Type)
                return InvokableMemberName + parameters;

            var name = Kind == AssemblyDocumentationMemberKind.Type
                ? InvokableTypeName
                : InvokableTypeName + "." + InvokableMemberName;

            return name + parameters;
        }
        private static string ShortenParameters(string parameters)
        {
            if (parameters.Length == 0)
                return parameters;

            // Nullable and value tuples collapse to the C# syntax, innermost first
            while (true)
            {
                var next = Regex.Replace(parameters, @"System\.Nullable<([^<>]+)>", "$1?");
                next = Regex.Replace(next, @"System\.ValueTuple<([^<>]+)>", "($1)");

                if (next == parameters)
                    break;

                parameters = next;
            }

            parameters = CodeLanguageProvider.Default.ReplaceAliases(parameters);

            // Namespaces add no value inside a parameter list, the tooltip keeps the full form
            return Regex.Replace(parameters, @"([A-Za-z_][A-Za-z0-9_]*\.)+", string.Empty);
        }

        public override bool Equals(object obj) => obj is AssemblyDocumentationMemberSignature s && s.Signature == Signature;
        public override int GetHashCode() => Signature != null ? Signature.GetHashCode() : 0;
        public override string ToString() => Signature;

        public static bool operator ==(AssemblyDocumentationMemberSignature left, AssemblyDocumentationMemberSignature right) => Equals(left, right);
        public static bool operator !=(AssemblyDocumentationMemberSignature left, AssemblyDocumentationMemberSignature right) => !Equals(left, right);

        public static bool TryParse(string docMemberSignature, out AssemblyDocumentationMemberSignature signature)
        {
            // var match = Regex.Match(signature, @"(.):(.+)\.([^.()]+)?(\(.+\)|$)");

            signature = null;

            if (string.IsNullOrEmpty(docMemberSignature)
                || docMemberSignature.Length < 3
                || !"FPTEM".Contains(docMemberSignature[0])
                || docMemberSignature[1] != ':')
                return false;

            // Type and member
            string typeName;
            string memberName;

            if (docMemberSignature[0] == 'T')
            {
                typeName = docMemberSignature.Substring(2);
                memberName = typeName;
            }
            else
            {
                var isMethod = docMemberSignature[0] == 'M' || docMemberSignature[0] == 'P';
                var variantIndex = isMethod ? docMemberSignature.IndexOf('(') : -1;
                if (variantIndex > 0)
                {
                    var typeIndex = docMemberSignature.LastIndexOf('.', variantIndex);
                    if (typeIndex < 0)
                        return false;

                    typeName = docMemberSignature.Substring(2, typeIndex - 2);
                    memberName = docMemberSignature.Substring(typeIndex + 1, variantIndex - typeIndex - 1);
                }
                else
                {
                    var typeIndex = docMemberSignature.LastIndexOf('.');
                    if (typeIndex < 0)
                        return false;

                    typeName = docMemberSignature.Substring(2, typeIndex - 2);
                    memberName = docMemberSignature.Substring(typeIndex + 1);
                }
            }

            // Type generic parameters
            byte typeGenericParametersCount = 0;

            var index = typeName.IndexOf('`');
            if (index == 0)
                return false;
            if (index > 0)
            {
                if (!byte.TryParse(typeName.Substring(index + 1), out typeGenericParametersCount))
                    typeGenericParametersCount = 0;
            }

            // Member generic parameters
            byte memberGenericParametersCount = 0;

            if (typeName != memberName)
            {
                index = memberName.IndexOf('`');
                if (index == 0)
                    return false;

                if (index > 0)
                {
                    if (index + 2 >= memberName.Length || memberName[index + 1] != '`')
                        return false;

                    if (!byte.TryParse(memberName.Substring(index + 2), out memberGenericParametersCount))
                        memberGenericParametersCount = 0;
                }
            }

            signature = new AssemblyDocumentationMemberSignature(docMemberSignature, typeName, memberName, typeGenericParametersCount, memberGenericParametersCount);
            return true;
        }
    }
}
