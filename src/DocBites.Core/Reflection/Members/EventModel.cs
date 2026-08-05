using System;

namespace DocBites.Reflection
{
    public sealed class EventModel : MemberModel
    {
        public override MemberAccess Access => (MemberAccess)Math.Max((int?)AddMethod?.Access ?? 0, (int?)RemoveMethod?.Access ?? 0);

        public bool IsAbstract => (AddMethod?.IsAbstract ?? RemoveMethod?.IsAbstract) == true;
        public bool IsVirtual => (AddMethod?.IsVirtual ?? RemoveMethod?.IsVirtual) == true;
        public bool IsFinal => (AddMethod?.IsFinal ?? RemoveMethod?.IsFinal) == true;
        public bool IsStatic => AddMethod?.IsStatic ?? RemoveMethod?.IsStatic ?? false;
        public bool CanOverride => (AddMethod?.CanOverride ?? RemoveMethod?.CanOverride) == true;

        public override ITypeReferenceModel ResultType => EventType;
        public ITypeReferenceModel EventType { get; internal set; }

        public MethodModel AddMethod { get; internal set; }
        public MethodModel RemoveMethod { get; internal set; }
    }
}
