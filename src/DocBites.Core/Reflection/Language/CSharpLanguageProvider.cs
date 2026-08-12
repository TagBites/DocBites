using System.Text;

namespace DocBites.Reflection
{
    internal class CSharpLanguageProvider : CodeLanguageProvider
    {
        internal static CodeLanguageProvider Instance { get; } = new CSharpLanguageProvider();

        public override CodeLanguage Name => CodeLanguage.CSharp;
        protected override Dictionary<string, string> Aliases { get; } = new()
        {
            {"System.Boolean","bool"},
            {"System.Byte","byte"},
            {"System.SByte","sbyte"},
            {"System.Char","char"},
            {"System.Decimal","decimal"},
            {"System.Double","double"},
            {"System.Single","float"},
            {"System.Int32","int"},
            {"System.UInt32","uint"},
            {"System.Int64","long"},
            {"System.UInt64","ulong"},
            {"System.Object","object"},
            {"System.Int16","short"},
            {"System.UInt16","ushort"},
            {"System.String","string"},
            {"System.Void","void"}
        };


        protected override string GetFieldFriendlySignature(FieldModel model, in MemberFriendlySignatureOptions options)
        {
            var sb = new StringBuilder();

            if (options.IncludeDeclaration)
            {
                sb.Append(WriteMemberDeclaration(model));
                sb.Append(' ');
            }

            if (options.IncludeMemberResultType)
            {
                var returnType = model.FieldType.GetFriendlyName(options.TypeNameOptions.SwitchWithParentName(model.DeclaringType, model.FieldType));
                sb.Append(returnType);
                sb.Append(' ');
            }

            sb.Append(model.Name);

            return sb.ToString();
        }
        protected override string GetEventFriendlySignature(EventModel model, in MemberFriendlySignatureOptions options)
        {
            var sb = new StringBuilder();

            if (options.IncludeDeclaration)
            {
                sb.Append(WriteMemberDeclaration(model));

                if (model.IsStatic)
                    sb.Append(" static");
                else if (model.IsVirtual)
                    sb.Append(" virtual");
                else if (model.AddMethod?.IsOverriding ?? model.RemoveMethod?.IsOverriding ?? false)
                    sb.Append(" override");
                else if (model.IsFinal)
                    sb.Append(" sealed");

                sb.Append(' ');
            }

            if (options.IncludeMemberResultType)
            {
                var returnType = model.EventType.GetFriendlyName(options.TypeNameOptions.SwitchWithParentName(model.DeclaringType, model.EventType));
                sb.Append(returnType);
                sb.Append(' ');
            }

            sb.Append(model.Name);

            return sb.ToString();
        }
        protected override string GetPropertyFriendlySignature(PropertyModel model, in MemberFriendlySignatureOptions options)
        {
            var sb = new StringBuilder();

            if (options.IncludeDeclaration)
            {
                sb.Append(WriteMemberDeclaration(model));

                if (model.IsStatic)
                    sb.Append(" static");
                else if (model.IsVirtual)
                    sb.Append(" virtual");
                else if (model.GetMethod?.IsOverriding ?? model.SetMethod?.IsOverriding ?? false)
                    sb.Append(" override");
                else if (model.IsFinal)
                    sb.Append(" sealed");

                sb.Append(' ');
            }

            if (options.IncludeMemberResultType)
            {
                var returnType = model.PropertyType.GetFriendlyName(options.TypeNameOptions.SwitchWithParentName(model.DeclaringType, model.PropertyType));
                sb.Append(returnType);
                sb.Append(' ');
            }

            sb.Append(model.Name);

            if (model.IsIndexer)
            {
                sb.Append('[');

                var parameters = WriteMemberParameters(model.DeclaringType, model.Parameters, false, options.IncludeParametersNames, options.TypeNameOptions);
                if (!string.IsNullOrEmpty(parameters))
                    sb.Append(parameters);

                sb.Append(']');
            }

            sb.Append(" { ");

            if (model.GetMethod != null)
                sb.Append("get; ");
            if (model.SetMethod != null)
                sb.Append("set; ");

            sb.Append('}');

            return sb.ToString();
        }
        protected override string GetMethodFriendlySignature(MethodModel model, in MemberFriendlySignatureOptions options)
        {
            var sb = new StringBuilder();

            if (options.IncludeDeclaration)
            {
                sb.Append(WriteMemberDeclaration(model));

                if (model.IsStatic)
                    sb.Append(" static");
                else if (model.IsVirtual)
                    sb.Append(" virtual");
                else if (model.IsOverriding)
                    sb.Append(" override");
                else if (model.IsFinal)
                    sb.Append(" sealed");

                sb.Append(' ');
            }

            if (options.IncludeMemberResultType && !model.IsConstructor && !OperatorNames.IsConversion(model.Name))
            {
                var returnType = model.ReturnType.GetFriendlyName(options.TypeNameOptions.SwitchWithParentName(model.DeclaringType, model.ReturnType));
                sb.Append(returnType);
                sb.Append(' ');
            }

            if (model.IsConstructor && model.DeclaringType != null)
            {
                var name = model.DeclaringType.Name;

                var index = name.IndexOf('`');
                sb.Append(index > 0 ? name[..index] : name);
            }
            else if (OperatorNames.TryGetSymbol(model.Name, out var operatorSymbol))
            {
                sb.Append("operator ");
                sb.Append(operatorSymbol);
            }
            else if (OperatorNames.IsConversion(model.Name))
            {
                sb.Append(model.Name == "op_Implicit" ? "implicit operator " : "explicit operator ");
                sb.Append(model.ReturnType.GetFriendlyName(options.TypeNameOptions.SwitchWithParentName(model.DeclaringType, model.ReturnType)));
            }
            else
                sb.Append(model.Name);

            // Parameters
            sb.Append('(');

            var parameters = WriteMemberParameters(model.DeclaringType, model.Parameters, model.IsExtension, options.IncludeParametersNames, options.TypeNameOptions);
            if (!string.IsNullOrEmpty(parameters))
                sb.Append(parameters);

            sb.Append(')');

            return sb.ToString();
        }
        protected override string GetTypeFriendlySignature(TypeModel model, in MemberFriendlySignatureOptions options)
        {
            var sb = new StringBuilder();

            if (model.Kind == TypeKind.Delegate)
                return GetDelegateFriendlySignature(model, options);

            if (options.IncludeDeclaration)
            {
                sb.Append(WriteMemberDeclaration(model));

                if (model.Kind == TypeKind.Class)
                {
                    if (model.IsStatic)
                        sb.Append(" static");
                    else if (model.IsAbstract)
                        sb.Append(" abstract");
                    else if (model.IsSealed)
                        sb.Append(" sealed");
                }

                sb.Append(' ');
            }

            sb.Append(GetTypeKindName(model.Kind));
            sb.Append(' ');

            sb.Append(GetTypeFriendlyName(model, FriendlyNameOptions.Normal));

            // Base type, implicit System.Enum and System.ValueType bases are not part of the C# declaration
            var nextType = " : ";
            if (model.Kind == TypeKind.Class && model.BaseType != null && !model.BaseType.IsSystemObjectType())
            {
                sb.Append(nextType);
                sb.Append(GetTypeFriendlyName(model.BaseType, options.TypeNameOptions));
                nextType = ", ";
            }

            // Interfaces
            foreach (var name in model.Interfaces)
            {
                sb.Append(nextType);
                sb.Append(GetTypeFriendlyName(name.InterfaceType, options.TypeNameOptions));
                nextType = ", ";
            }

            return sb.ToString();
        }
        private string GetDelegateFriendlySignature(TypeModel model, in MemberFriendlySignatureOptions options)
        {
            var sb = new StringBuilder();
            var invoke = model.GetInvokeMethod();

            if (options.IncludeDeclaration)
            {
                sb.Append(WriteMemberDeclaration(model));
                sb.Append(' ');
            }

            sb.Append("delegate ");

            if (invoke != null)
            {
                sb.Append(invoke.ReturnType.GetFriendlyName(options.TypeNameOptions.SwitchWithParentName(model, invoke.ReturnType)));
                sb.Append(' ');
            }

            sb.Append(GetTypeFriendlyName(model, FriendlyNameOptions.Normal));
            sb.Append('(');

            if (invoke != null)
                sb.Append(WriteMemberParameters(model, invoke.Parameters, false, options.IncludeParametersNames, options.TypeNameOptions));

            sb.Append(')');

            return sb.ToString();
        }
        private string WriteMemberDeclaration(MemberModel model)
        {
            var sb = new StringBuilder();

            sb.Append(GetAccessString(model.Access));

            return sb.ToString();
        }
        private string WriteMemberParameters(ITypeReferenceModel declaringType, IList<ParameterModel> parameters, bool isExtension, bool includeNames, in FriendlyNameOptions options)
        {
            StringBuilder sb = null;

            for (var i = 0; i < parameters.Count; i++)
            {
                if (sb != null)
                    sb.Append(", ");
                else
                    sb = new StringBuilder();

                var parameter = parameters[i];
                var name = parameter.ParameterType.GetFriendlyName(options.SwitchWithParentName(declaringType, parameter.ParameterType));

                if (isExtension)
                    sb.Append("this ");

                if (parameter.IsIn)
                    sb.Append("in ");

                if ((parameter.IsOut || parameter.IsRef) && name.EndsWith("&"))
                    sb.Append((parameter.IsOut ? "out " : "ref ") + name[..^1]);
                else
                    sb.Append(name);

                if (includeNames)
                {
                    sb.Append(' ');
                    sb.Append(parameter.Name);
                }
            }

            return sb?.ToString();
        }

        protected override string GetLanguageTypeSyntax(ITypeReferenceModel model, in FriendlyNameOptions options)
        {
            if (model.IsSystemNullable())
                return GetTypeFriendlyName(model.Arguments[0], options) + "?";

            if (model.IsSystemValueTuple())
            {
                var sb = new StringBuilder("(");

                for (var i = 0; i < model.Arguments.Count; i++)
                {
                    if (i > 0)
                        sb.Append(", ");

                    sb.Append(GetTypeFriendlyName(model.Arguments[i], options));
                }

                return sb.Append(')').ToString();
            }

            return null;
        }
    }
}
