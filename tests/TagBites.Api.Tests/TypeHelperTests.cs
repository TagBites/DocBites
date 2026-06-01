using System.Linq;
using TagBites.Api.Tests.Assembly;
using TagBites.Reflection;
using Xunit;

namespace TagBites.Api.Tests
{
    public class TypeHelperTests
    {
        [Fact]
        public void TypesSignaturesAndFriendlyNamesTests()
        {
            // Pointers
            var pointersClass = TestAssemblyProvider.GetType(typeof(PointersClass));

            Assert.Equal("TagBites.Api.Tests.Assembly.PointersClass, TagBites.Api.Tests.Assembly.dll, Version=1.0.0.1", pointersClass.Signature);
            Assert.Equal("TagBites.Api.Tests.Assembly.PointersClass", pointersClass.GetFriendlyName(FriendlyNameOptions.Full));

            // Templates
            var templatesClass = TestAssemblyProvider.GetType(typeof(TemplatesClass<,>));
            var propertyWithNestedTemplate = templatesClass.Properties.First(x => x.Name == "PropertyWithNestedTemplate");
            var methodWithTemplates = templatesClass.Methods.First(x => x.Name == "MethodWithTemplates");

            Assert.Equal("TagBites.Api.Tests.Assembly.TemplatesClass`2<[$TP1`0],[$TP2`1]>, TagBites.Api.Tests.Assembly.dll, Version=1.0.0.1", templatesClass.Signature);
            Assert.Equal("TagBites.Api.Tests.Assembly.TemplatesClass<TP1, TP2>", templatesClass.GetFriendlyName(FriendlyNameOptions.Full));

            Assert.Equal("TagBites.Api.Tests.Assembly.TemplatesClass`2<[TagBites.Api.Tests.Assembly.TemplatesClass`2<[System.Int32, System.Runtime, Version=10.0.0.0],[System.Int64, System.Runtime, Version=10.0.0.0]>, TagBites.Api.Tests.Assembly.dll, Version=1.0.0.1],[TagBites.Api.Tests.Assembly.TemplatesClass`2<[System.Single, System.Runtime, Version=10.0.0.0],[System.Double, System.Runtime, Version=10.0.0.0]>, TagBites.Api.Tests.Assembly.dll, Version=1.0.0.1]>, TagBites.Api.Tests.Assembly.dll, Version=1.0.0.1", propertyWithNestedTemplate.PropertyType.Signature);
            Assert.Equal("TagBites.Api.Tests.Assembly.TemplatesClass<TagBites.Api.Tests.Assembly.TemplatesClass<int, long>, TagBites.Api.Tests.Assembly.TemplatesClass<float, double>>", propertyWithNestedTemplate.PropertyType.GetFriendlyName(FriendlyNameOptions.Full));

            Assert.Equal("TagBites.Api.Tests.Assembly.TemplatesClass`2<[$TP1`0],[$TM2``1]>[], TagBites.Api.Tests.Assembly.dll, Version=1.0.0.1", methodWithTemplates.ReturnType.Signature);
            Assert.Equal("TagBites.Api.Tests.Assembly.TemplatesClass<TP1, TM2>[]", methodWithTemplates.ReturnType.GetFriendlyName(FriendlyNameOptions.Full));

            Assert.Equal("System.Func`1<[TagBites.Api.Tests.Assembly.TemplatesClass`2<[$TM1``0[,]],[$TP2`1]>, TagBites.Api.Tests.Assembly.dll, Version=1.0.0.1]>, System.Runtime, Version=10.0.0.0", methodWithTemplates.Parameters[0].ParameterType.Signature);
            Assert.Equal("System.Func<TagBites.Api.Tests.Assembly.TemplatesClass<TM1[,], TP2>>", methodWithTemplates.Parameters[0].ParameterType.GetFriendlyName(FriendlyNameOptions.Full));

            // Nested templates
            var nestedTemplatesClass = TestAssemblyProvider.GetType(typeof(TemplatesClass<,>.NestedTemplatesClass<,>));

            var f = nestedTemplatesClass.GetFriendlyName();
        }
    }
}
