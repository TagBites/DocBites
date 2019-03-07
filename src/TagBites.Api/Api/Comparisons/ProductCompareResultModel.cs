using System.Collections.Generic;

namespace TagBites.Api
{
    public sealed class ProductCompareResultModel
    {

        public IList<TypeCompareResultModel> DifferentTypes { get; set; } = new List<TypeCompareResultModel>();
    }
}
