using System.Collections.Generic;

namespace DocBites.Reflection
{
    internal static class OperatorNames
    {
        private static readonly Dictionary<string, string> s_symbols = new Dictionary<string, string>
        {
            { "op_Addition", "+" },
            { "op_Subtraction", "-" },
            { "op_Multiply", "*" },
            { "op_Division", "/" },
            { "op_Modulus", "%" },
            { "op_Equality", "==" },
            { "op_Inequality", "!=" },
            { "op_GreaterThan", ">" },
            { "op_LessThan", "<" },
            { "op_GreaterThanOrEqual", ">=" },
            { "op_LessThanOrEqual", "<=" },
            { "op_BitwiseAnd", "&" },
            { "op_BitwiseOr", "|" },
            { "op_ExclusiveOr", "^" },
            { "op_OnesComplement", "~" },
            { "op_LogicalNot", "!" },
            { "op_UnaryNegation", "-" },
            { "op_UnaryPlus", "+" },
            { "op_Increment", "++" },
            { "op_Decrement", "--" },
            { "op_LeftShift", "<<" },
            { "op_RightShift", ">>" },
            { "op_True", "true" },
            { "op_False", "false" }
        };


        internal static bool TryGetSymbol(string methodName, out string symbol) => s_symbols.TryGetValue(methodName, out symbol);
        internal static bool IsConversion(string methodName) => methodName is "op_Implicit" or "op_Explicit";
    }
}
