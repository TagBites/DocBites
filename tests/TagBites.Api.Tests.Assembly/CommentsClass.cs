using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace TagBites.Api.Tests.Assembly
{
    /// <summary>
    /// Class summary
    /// </summary>
    /// <example>
    /// Usage example
    /// </example>
    public class CommentsClass
    {
        /// <summary>
        /// Field summary
        /// </summary>
        /// <example>
        /// Usage example
        /// </example>
        public int Field;

        /// <summary>
        /// Property summary
        /// </summary>
        /// <example>
        /// Usage example
        /// </example>
        public int Property { get; set; }

        /// <summary>
        /// Summary with see also field (<see cref="Field"/>) 
        /// </summary>
        public int SeeField { get; set; }

        /// <summary>
        /// Summary with see also field (<see cref="Property"/>) 
        /// </summary>
        public int SeeProperty { get; set; }

        /// <summary>
        /// Summary with see also pointer class (<see cref="PointersClass"/>) 
        /// </summary>
        public int SeeClass { get; set; }

        /// <summary>
        /// Summary with see also pointer class (<see cref="TemplatesClass{TP1,TP2}.MethodWithSelfParameter(Func{TemplatesClass{TP1, TP2}})"/>) 
        /// </summary>
        public int SeeMethod { get; set; }

        /// <summary>
        /// Indexer summary
        /// </summary>
        /// <param name="index">index comment</param>
        /// <returns>
        /// Returns comment 
        /// </returns>
        /// <example>
        /// Usage example
        /// </example>
        public int this[int index] { get => 0; set { } }

        /// <summary>
        /// Constructor 1 summary
        /// </summary>
        /// <param name="property">property comment</param>
        /// <example>
        /// Usage example
        /// </example>
        public CommentsClass(int property)
        { }
        /// <summary>
        /// Constructor 2 summary
        /// </summary>
        /// <param name="field">field comment</param>
        /// <param name="property">property comment</param>
        /// <example>
        /// Usage example
        /// </example>
        public CommentsClass(int field, int property)
        { }


        /// <summary>
        /// Method(a) summary
        /// </summary>
        /// <param name="a">a comment</param>
        /// <returns>returns comment</returns>
        /// <example>
        /// Method example
        /// </example>
        public int Method(string a) => 0;
        /// <summary>
        /// Method(a,b) summary
        /// </summary>
        /// <param name="a">a comment</param>
        /// <param name="b">b comment</param>
        /// <returns>returns comment</returns>
        /// <example>
        /// Method example
        /// </example>
        public int Method(string a, bool b) => 0;
    }
}
