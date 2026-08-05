using System;
using System.Linq;
using DocBites.Tests.Assembly;
using DocBites.Tests.ReferenceAssembly;
using DocBites.Reflection;

namespace DocBites.Tests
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
