using DocBites.Reflection;
using DocBites.Tests.Assembly;
using DocBites.Tests.ReferenceAssembly;

namespace DocBites.Tests
{
    internal static class TestAssemblyProvider
    {
        public static string TestAssemblyFileName => typeof(PointersClass).Assembly.Location;
        public static AssemblyModel TestAssembly
        {
            get
            {
                if (field == null)
                {
                    var path = TestAssemblyFileName;
                    field = new AssemblyAnalyzer().Analyze(path);
                }

                return field;
            }
        }

        public static string TestReferenceAssemblyFileName => typeof(MyClass).Assembly.Location;


        public static TypeModel GetType(Type type)
        {
            return TestAssembly.Types.FirstOrDefault(x => x.Name == type.Name);
        }
    }
}
