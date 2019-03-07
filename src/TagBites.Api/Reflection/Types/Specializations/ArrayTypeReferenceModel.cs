using System;
using System.Collections.Generic;

namespace TagBites.Reflection
{
    public class ArrayTypeReferenceModel : SpecializedTypeReferenceModel
    {
        public override bool IsArray => true;
        public IList<(int From, int? To)> Dimensions
        {
            get
            {
                if (SpecializedType.Length == 0)
                    return new[] { (0, (int?)null) };

                var v = SpecializedType.Substring(1, SpecializedType.Length - 2);
                var parts = v.Split(',');
                var result = new (int, int?)[parts.Length];

                for (var i = 0; i < parts.Length; i++)
                {
                    if (parts[i].Length == 0)
                        result[i] = (0, null);
                    else
                    {
                        var ranges = parts[i].Split(new[] { ".." }, StringSplitOptions.None);
                        var from = ranges[0].Length == 0 ? 0 : int.Parse(ranges[0]);
                        var to = ranges[1].Length == 0 ? (int?)null : int.Parse(ranges[1]);
                        result[i] = (from, to);
                    }
                }

                return result;
            }
        }

        internal ArrayTypeReferenceModel(ITypeReferenceModel element, string specializedType)
            : base(element, specializedType)
        { }
    }
}
