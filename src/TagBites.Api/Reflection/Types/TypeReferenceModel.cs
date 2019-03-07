using System.Collections.Generic;

namespace TagBites.Reflection
{
    public abstract class TypeReferenceModel : ITypeReferenceModel
    {
        public static readonly ITypeReferenceModel[] EmptyTypes = new ITypeReferenceModel[0];

        private string _signature;

        public string Signature => _signature ?? (_signature = TypeManager.GetSignature(this));

        public virtual bool IsSpecializedType => false;
        public virtual bool IsGenericParameter => false;

        public virtual ITypeReferenceModel DeclaringType => null;
        public virtual AssemblyReferenceModel Assembly => null;
        public virtual string Namespace => null;
        public string Name { get; }

        public virtual IList<ITypeReferenceModel> Arguments => EmptyTypes;

        protected TypeReferenceModel(string name)
        {
            Name = name;
        }


        public override string ToString() => this.GetFriendlyName();
    }
}
