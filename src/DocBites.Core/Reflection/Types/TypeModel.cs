namespace DocBites.Reflection
{
    public class TypeModel : MemberModel, ITypeReferenceModel
    {
        public TypeKind Kind { get; set; }
        public bool IsAbstract { get; set; }
        public bool IsSealed { get; set; }
        public bool IsStatic => IsAbstract && IsSealed;

        public AssemblyReferenceModel Assembly { get; set; }
        public string FullName
        {
            get
            {
                if (!string.IsNullOrEmpty(Namespace))
                    return $"{Namespace}.{Name}";

                if (DeclaringType is TypeModel t)
                    return $"{t.FullName}.{Name}";

                return Name;
            }
        }
        public string Namespace { get; internal set; }
        public IList<GenericParameterTypeModel> GenericParameters { get; } = new List<GenericParameterTypeModel>();

        public override ITypeReferenceModel ResultType => this;
        public ITypeReferenceModel BaseType { get; set; }
        public IList<TypeInterfaceModel> Interfaces { get; } = new List<TypeInterfaceModel>();

        public IList<EventModel> Events { get; } = new List<EventModel>();
        public IList<FieldModel> Fields { get; } = new List<FieldModel>();
        public IList<PropertyModel> Properties { get; } = new List<PropertyModel>();
        public IList<MethodModel> Methods { get; } = new List<MethodModel>();

        bool ITypeReferenceModel.IsGenericParameter => false;
        bool ITypeReferenceModel.IsSpecializedType => false;
        IList<ITypeReferenceModel> ITypeReferenceModel.Arguments => [.. GenericParameters.Cast<ITypeReferenceModel>()];


        internal void AddMember(MemberModel member)
        {
            switch (member)
            {
                case EventModel e: Events.Add(e); break;
                case FieldModel f: Fields.Add(f); break;
                case PropertyModel p: Properties.Add(p); break;
                case MethodModel m: Methods.Add(m); break;
            }
        }

        public IEnumerable<MemberModel> GetMembers()
        {
            foreach (var member in Events)
                yield return member;

            foreach (var member in Fields)
                yield return member;

            foreach (var member in Properties)
                yield return member;

            foreach (var member in GetConstructors())
                yield return member;

            foreach (var member in GetNamedMethods())
                yield return member;
        }
        public IEnumerable<MemberModel> GetAllMembers()
        {
            foreach (var member in Events)
                yield return member;

            foreach (var member in Fields)
                yield return member;

            foreach (var member in Properties)
                yield return member;

            foreach (var member in Methods)
                yield return member;
        }
        public IEnumerable<PropertyModel> GetIndexers() => Properties.Where(x => x.IsIndexer);
        public IEnumerable<PropertyModel> GetNamedProperties() => Properties.Where(x => !x.IsIndexer);
        public IEnumerable<MethodModel> GetConstructors() => Methods.Where(x => x.IsConstructor);
        public MethodModel GetInvokeMethod() => Kind == TypeKind.Delegate ? Methods.FirstOrDefault(x => x.Name == "Invoke") : null;
        public IEnumerable<MethodModel> GetNamedMethods() => Methods.Where(x => x.IsNamed);
    }
}
