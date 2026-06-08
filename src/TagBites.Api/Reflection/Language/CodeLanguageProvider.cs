using System;
using System.Collections.Generic;
using System.Text;

namespace TagBites.Reflection
{
    public abstract class CodeLanguageProvider
    {
        private static CodeLanguageProvider s_default;

        public static CodeLanguageProvider Default { get => s_default ?? (s_default = CSharpLanguageProvider.Instance); set => s_default = value; }

        public abstract CodeLanguage Name { get; }
        protected virtual string NamespaceSeparator => ".";
        protected abstract Dictionary<string, string> Aliases { get; }


        internal string ReplaceAliases(string text)
        {
            foreach (var alias in Aliases)
                text = System.Text.RegularExpressions.Regex.Replace(text, $@"(?<![\w.]){System.Text.RegularExpressions.Regex.Escape(alias.Key)}(?![\w])", alias.Value);

            return text;
        }

        public string GetAlias(ITypeReferenceModel model)
        {
            if (model.IsGenericParameter || model.IsSpecializedType || model.Arguments.Count > 0 || model.DeclaringType != null)
                return null;

            var fullName = (model.Namespace ?? string.Empty) + "." + model.Name;
            return Aliases.TryGetValue(fullName, out var alias) ? alias : null;
        }
        public virtual string GetTypeFriendlyName(ITypeReferenceModel model, in FriendlyNameOptions options)
        {
            if (model.IsSpecializedType)
                return GetTypeFriendlyName(((SpecializedTypeReferenceModel)model).Element, options) + ((SpecializedTypeReferenceModel)model).SpecializedType;

            if (model.IsGenericParameter)
                return model.Name;

            if (options.WithAliases)
            {
                var alias = GetAlias(model);

                if (!string.IsNullOrEmpty(alias))
                    return alias;
            }

            if (options.WithCSharpFeatures)
            {
                var languageType = GetLanguageTypeSyntax(model, options);
                if (!string.IsNullOrEmpty(languageType))
                    return languageType;
            }

            var sb = new StringBuilder();

            if (options.WithParentName && model.DeclaringType != null)
            {
                sb.Append(model.DeclaringType.GetFriendlyName(options));
                sb.Append(NamespaceSeparator);
            }
            else if (options.WithNamespaces && !string.IsNullOrEmpty(model.Namespace))
            {
                sb.Append(model.Namespace.Replace(".", NamespaceSeparator));
                sb.Append(NamespaceSeparator);
            }

            var idx = model.Name.IndexOf('`');
            sb.Append(idx > 0 ? model.Name.Substring(0, idx) : model.Name);

            // Arguments
            var parameters = GetGenericParametersSyntax(model.GetLocalArguments(), options);
            if (!string.IsNullOrEmpty(parameters))
                sb.Append(parameters);

            return sb.ToString();
        }
        public virtual string GetTypeNamespace(ITypeReferenceModel model)
        {
            return model.Namespace?.Replace(".", NamespaceSeparator);
        }

        public string GetMemberFriendlySignature(MemberModel member, in MemberFriendlySignatureOptions options)
        {
            switch (member)
            {
                case FieldModel m: return GetFieldFriendlySignature(m, options);
                case EventModel m: return GetEventFriendlySignature(m, options);
                case PropertyModel m: return GetPropertyFriendlySignature(m, options);
                case MethodModel m: return GetMethodFriendlySignature(m, options);
                case TypeModel m: return GetTypeFriendlySignature(m, options);
                default: throw new NotSupportedException();
            }
        }
        protected abstract string GetFieldFriendlySignature(FieldModel model, in MemberFriendlySignatureOptions options);
        protected abstract string GetEventFriendlySignature(EventModel model, in MemberFriendlySignatureOptions options);
        protected abstract string GetPropertyFriendlySignature(PropertyModel model, in MemberFriendlySignatureOptions options);
        protected abstract string GetMethodFriendlySignature(MethodModel model, in MemberFriendlySignatureOptions options);
        protected abstract string GetTypeFriendlySignature(TypeModel model, in MemberFriendlySignatureOptions options);

        protected virtual string GetLanguageTypeSyntax(ITypeReferenceModel model, in FriendlyNameOptions options) => null;
        protected virtual string GetGenericParametersSyntax(IEnumerable<ITypeReferenceModel> parameters, in FriendlyNameOptions options)
        {
            StringBuilder sb = null;

            foreach (var argument in parameters)
            {
                if (sb != null)
                    sb.Append(", ");
                else
                {
                    sb = new StringBuilder();
                    sb.Append('<');
                }

                sb.Append(argument.GetFriendlyName(options));
            }


            if (sb != null)
                sb.Append(">");

            return sb?.ToString();
        }

        protected virtual string GetTypeKindName(TypeKind kind)
        {
            switch (kind)
            {
                case TypeKind.Class: return "class";
                case TypeKind.ValueType: return "struct";
                case TypeKind.Interface: return "interface";
                case TypeKind.Enum: return "enum";
                case TypeKind.Delegate: return "delegate";
                default: throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
            }
        }
        protected virtual string GetAccessString(MemberAccess access)
        {
            switch (access)
            {
                case MemberAccess.Private: return "private";
                case MemberAccess.ProtectedPrivate: return "protected private";
                case MemberAccess.Internal: return "internal";
                case MemberAccess.Protected: return "protected";
                case MemberAccess.ProtectedInternal: return "protected internal";
                case MemberAccess.Public: return "public";
                default: throw new ArgumentOutOfRangeException(nameof(access), access, null);
            }
        }

        public static CodeLanguageProvider GetByName(CodeLanguage? language)
        {
            if (!language.HasValue)
                return Default;

            switch (language.Value)
            {
                case CodeLanguage.CSharp: return CSharpLanguageProvider.Instance;
                default: throw new NotSupportedException();
            }
        }
    }
}
