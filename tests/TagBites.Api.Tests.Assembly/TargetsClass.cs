namespace TagBites.Api.Tests.Assembly
{
    public class TargetsClass
    {
        public int SharedProperty { get; set; }


        public void SharedMethod() { }

#if NET10_0_OR_GREATER
        /// <summary>
        /// Available on the modern target only.
        /// </summary>
        public void ModernMethod() { }
#endif
    }

#if NET10_0_OR_GREATER
    public class ModernOnlyClass
    {
        public int Value { get; set; }
    }
#endif
}
