using System;
using System.Collections.Generic;
using System.Text;

namespace TagBites.Api.Tests.Assembly
{
    /// <summary>
    /// public unsafe class PointersClass
    /// </summary>
    public unsafe class PointersClass
    {
        /// <summary>
        /// public void MethodWithPointerParameter(int* ptrIntParam) { }
        /// </summary>
        /// <param name="ptrIntParam">ptrIntParam comment</param>
        public void MethodWithPointerParameter(int* ptrIntParam) { }

        /// <summary>
        /// public void MethodWithRefParameter(ref int refIntParam) { }
        /// </summary>
        /// <param name="refIntParam">refIntParam comment</param>
        public void MethodWithRefParameter(ref int refIntParam) { }

        /// <summary>
        /// public void MethodWithOutParameter(out int outIntParam) =&gt; outIntParam = 0;
        /// </summary>
        /// <param name="outIntParam">outIntParam comment</param>
        public void MethodWithOutParameter(out int outIntParam) => outIntParam = 0;
    }
}
