using System;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace TagBites.Reflection
{
    class CodeAnalyze
    {
        public void Analyze(MethodDefinition method)
        {
            foreach (var instruction in method.Body.Instructions)
            {
                if (instruction.OpCode == OpCodes.Call)
                {
                    var mRef = (MethodReference)instruction.Operand;

                    if (mRef != null && string.Equals(mRef.FullName, method.FullName, StringComparison.InvariantCultureIgnoreCase))
                    {
                        return;
                    }
                }
            }
        }
    }
}
