using TagBites.Api.Tests.Assembly;

namespace TagBites.Api.Tests.ReferenceAssembly
{
    public class MyClass
    {
        public void Method1()
        {
            var cc = new CommentsClass(0, 1);
            Test(cc.Property);
            Test(cc.Field);
            Test(cc.Method("a"));
        }

        public void Method2()
        {
            var tc = new TemplatesClass<int, int>(null);
            Test(tc.MethodWithTemplates<int, int>(() => null));
        }

        private void Test(object item)
        {

        }
    }
}
