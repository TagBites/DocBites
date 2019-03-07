using System;
using System.Collections.Generic;

namespace TagBites.Reflection
{
    public sealed class PropertyModel : MemberModel
    {
        public override MemberAccess Access => (MemberAccess)Math.Max((int?)GetMethod?.Access ?? 0, (int?)SetMethod?.Access ?? 0);

        public bool IsAbstract => (GetMethod?.IsAbstract ?? SetMethod?.IsAbstract) == true;
        public bool IsVirtual => (GetMethod?.IsVirtual ?? SetMethod?.IsVirtual) == true;
        public bool IsFinal => (GetMethod?.IsFinal ?? SetMethod?.IsFinal) == true;
        public bool IsIndexer => Parameters.Count > 0;
        public bool IsStatic => GetMethod?.IsStatic ?? SetMethod?.IsStatic ?? false;
        public bool CanOverride => (GetMethod?.CanOverride ?? SetMethod?.CanOverride) == true;

        public override ITypeReferenceModel ResultType => PropertyType;
        public ITypeReferenceModel PropertyType { get; internal set; }

        public List<ParameterModel> Parameters { get; internal set; } = new List<ParameterModel>();
        public MethodModel GetMethod { get; internal set; }
        public MethodModel SetMethod { get; internal set; }
    }
}
