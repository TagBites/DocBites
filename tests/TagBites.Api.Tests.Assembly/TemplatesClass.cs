using System;

namespace TagBites.Api.Tests.Assembly
{
    /// <summary>
    /// public class TemplatesClass&lt;TP1, TP2&gt;
    /// </summary>
    /// <typeparam name="TP1">TP1 comment</typeparam>
    /// <typeparam name="TP2">TP2 comment</typeparam>
    public class TemplatesClass<TP1, TP2>
    {
        /// <summary>
        /// TemplatesClass&lt;TP1, TP2&gt; PropertyWithDeclaringType { get; set; }
        /// </summary>
        public TemplatesClass<TP1, TP2> PropertyWithDeclaringType { get; set; }

        /// <summary>
        /// public TemplatesClass&lt;TemplatesClass&lt;int, long&gt;, TemplatesClass&lt;float, double&gt;&gt; PropertyWithNestedTemplate { get; set; }
        /// </summary>
        public TemplatesClass<TemplatesClass<int, long>, TemplatesClass<float, double>> PropertyWithNestedTemplate { get; set; }

        /// <summary>
        /// public TemplatesClass(TemplatesClass&lt;TP1, TP2&gt; propertyWithDeclaringType)
        /// </summary>
        /// <param name="propertyWithDeclaringType">TemplatesClass&lt;TP1, TP2&gt; propertyWithDeclaringType</param>
        public TemplatesClass(TemplatesClass<TP1, TP2> propertyWithDeclaringType)
        {
            PropertyWithDeclaringType = propertyWithDeclaringType;
        }


        /// <summary>
        /// public void MethodWithSelfParameter(Func&lt;TemplatesClass&lt;TP1, TP2&gt;&gt; argument) { }
        /// </summary>
        /// <param name="argument">Func&lt;TemplatesClass&lt;TP1, TP2&gt;&gt; argument</param>
        public void MethodWithSelfParameter(Func<TemplatesClass<TP1, TP2>> argument) { }

        /// <summary>
        /// public TemplatesClass&lt;TP1, TM2&gt;[] MethodWithTemplates&lt;TM1, TM2&gt;(Func&lt;TemplatesClass&lt;TM1[,], TP2&gt;&gt; argument) =&gt; null;
        /// </summary>
        /// <typeparam name="TM1">TM1 comment</typeparam>
        /// <typeparam name="TM2">TM2 comment</typeparam>
        /// <param name="argument">Func&lt;TemplatesClass&lt;TM1[,], TP2&gt;&gt;</param>
        /// <returns>TemplatesClass&lt;TP1, TM2&gt;[]</returns>
        public TemplatesClass<TP1, TM2>[] MethodWithTemplates<TM1, TM2>(Func<TemplatesClass<TM1[,], TP2>> argument) => null;

        /// <summary>
        /// public class NestedTemplatesClass&lt;TNested1, TNested2&gt;
        /// </summary>
        /// <typeparam name="TNested1">TNested1 comment</typeparam>
        /// <typeparam name="TNested2">TNested2 comment</typeparam>
        public class NestedTemplatesClass<TNested1, TNested2>
        {
            /// <summary>
            /// public NestedTemplatesClass()
            /// </summary>
            public NestedTemplatesClass()
            { }


            /// <summary>
            /// public NestedTemplatesClass&lt;TNested1, TemplatesClass&lt;TM1, TP2&gt;&gt; NestedMethodWithTemplates&lt;TM1, TM2&gt;(TemplatesClass&lt;TM1, TP1&gt;.NestedTemplatesClass&lt;TM2, TNested1&gt; argument) =&gt; null;
            /// </summary>
            /// <typeparam name="TM1">TM1 comment</typeparam>
            /// <typeparam name="TM2">TM2 comment</typeparam>
            /// <param name="argument">TemplatesClass&lt;TM1, TP1&gt;.NestedTemplatesClass&lt;TM2, TNested1&gt;</param>
            /// <returns>NestedTemplatesClass&lt;TNested1, TemplatesClass&lt;TM1, TP2&gt;&gt;</returns>
            public NestedTemplatesClass<TNested1, TemplatesClass<TM1, TP2>> NestedMethodWithTemplates<TM1, TM2>(TemplatesClass<TM1, TP1>.NestedTemplatesClass<TM2, TNested1> argument) => null;
        }
    }
}
