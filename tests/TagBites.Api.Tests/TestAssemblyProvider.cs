using System;
using System.Linq;
using TagBites.Reflection;
using TestAssembly;

namespace TagBites.Api.Tests
{
    internal static class TestAssemblyProvider
    {
        private static AssemblyModel s_testAssembly;

        public static AssemblyModel TestAssembly
        {
            get
            {
                if (s_testAssembly == null)
                {
                    var path = typeof(PointersClass).Assembly.Location;
                    s_testAssembly = new AssemblyAnalyzer().Analyze(path);
                }

                return s_testAssembly;
            }
        }


        public static TypeModel GetType(Type type)
        {
            return TestAssembly.Types.FirstOrDefault(x => x.Name == type.Name);
        }
    }
}
