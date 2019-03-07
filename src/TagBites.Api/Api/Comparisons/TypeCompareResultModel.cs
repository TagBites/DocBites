using System.Collections.Generic;

namespace TagBites.Api
{
    public sealed class TypeCompareResultModel
    {
        public string Namespace { get; set; }
        public string Name { get; set; }
        public string FullName { get; set; }

        public IList<MemberCompareResultModel> Members { get; } = new List<MemberCompareResultModel>();


        public override string ToString()
        {
            return FullName;
        }
    }
}
