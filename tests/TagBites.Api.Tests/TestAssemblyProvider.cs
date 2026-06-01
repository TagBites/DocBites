using System;
using System.Linq;
using TagBites.Api.Tests.Assembly;
using TagBites.Api.Tests.ReferenceAssembly;
using TagBites.Reflection;

namespace TagBites.Api.Tests
{
    internal static class TestAssemblyProvider
    {
        private static AssemblyModel s_testAssembly;

        public static string TestAssemblyFileName => typeof(PointersClass).Assembly.Location;
        public static AssemblyModel TestAssembly
        {
            get
            {
                if (s_testAssembly == null)
                {
                    var path = TestAssemblyFileName;
                    s_testAssembly = new AssemblyAnalyzer().Analyze(path);
                }

                return s_testAssembly;
            }
        }

        public static string TestReferenceAssemblyFileName => typeof(MyClass).Assembly.Location;


        public static TypeModel GetType(Type type)
        {
            return TestAssembly.Types.FirstOrDefault(x => x.Name == type.Name);
        }
    }
}
