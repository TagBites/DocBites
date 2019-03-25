using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TagBites.Reflection;
using TestAssembly;

namespace TagBites.Api.Tests
{
    [TestClass]
    public class TypeHelperTests
    {
        [TestMethod]
        public void TypesSignaturesAndFriendlyNamesTests()
        {
            // Pointers
            var pointersClass = TestAssemblyProvider.GetType(typeof(PointersClass));

            Assert.AreEqual("TestAssembly.PointersClass, TestAssembly.dll, Version=1.0.0.1", pointersClass.Signature);
            Assert.AreEqual("TestAssembly.PointersClass", pointersClass.GetFriendlyName(FriendlyNameOptions.Full));

            // Templates
            var templatesClass = TestAssemblyProvider.GetType(typeof(TemplatesClass<,>));
            var propertyWithNestedTemplate = templatesClass.Properties.First(x => x.Name == "PropertyWithNestedTemplate");
            var methodWithTemplates = templatesClass.Methods.First(x => x.Name == "MethodWithTemplates");

            Assert.AreEqual("TestAssembly.TemplatesClass`2<[$TP1],[$TP2]>, TestAssembly.dll, Version=1.0.0.1", templatesClass.Signature);
            Assert.AreEqual("TestAssembly.TemplatesClass<TP1, TP2>", templatesClass.GetFriendlyName(FriendlyNameOptions.Full));

            Assert.AreEqual("TestAssembly.TemplatesClass`2<[TestAssembly.TemplatesClass`2<[System.Int32, netstandard, Version=2.0.0.0],[System.Int64, netstandard, Version=2.0.0.0]>, TestAssembly.dll, Version=1.0.0.1],[TestAssembly.TemplatesClass`2<[System.Single, netstandard, Version=2.0.0.0],[System.Double, netstandard, Version=2.0.0.0]>, TestAssembly.dll, Version=1.0.0.1]>, TestAssembly.dll, Version=1.0.0.1", propertyWithNestedTemplate.PropertyType.Signature);
            Assert.AreEqual("TestAssembly.TemplatesClass<TestAssembly.TemplatesClass<int, long>, TestAssembly.TemplatesClass<float, double>>", propertyWithNestedTemplate.PropertyType.GetFullFriendlyName());

            Assert.AreEqual("TestAssembly.TemplatesClass`2<[$TP1],[$$TM2]>[], TestAssembly.dll, Version=1.0.0.1", methodWithTemplates.ReturnType.Signature);
            Assert.AreEqual("TestAssembly.TemplatesClass<TP1, TM2>[]", methodWithTemplates.ReturnType.GetFriendlyName(FriendlyNameOptions.Full));

            Assert.AreEqual("System.Func`1<[TestAssembly.TemplatesClass`2<[$$TM1[,]],[$TP2]>, TestAssembly.dll, Version=1.0.0.1]>, netstandard, Version=2.0.0.0", methodWithTemplates.Parameters[0].ParameterType.Signature);
            Assert.AreEqual("System.Func<TestAssembly.TemplatesClass<TM1[,], TP2>>", methodWithTemplates.Parameters[0].ParameterType.GetFriendlyName(FriendlyNameOptions.Full));

            // Nested templates
            var nestedTemplatesClass = TestAssemblyProvider.GetType(typeof(TemplatesClass<,>.NestedTemplatesClass<,>));

            var f = nestedTemplatesClass.GetFriendlyName();
        }
    }
}
