using System.Linq;
using TagBites.Api.Tests.Assembly;
using TagBites.Reflection;
using Xunit;

namespace TagBites.Api.Tests
{
    public class FriendlySignatureTests
    {
        [Fact]
        public void StaticMethod()
        {
            var method = TestAssemblyProvider.GetType(typeof(SignaturesClass)).GetNamedMethods().First(x => x.Name == "Create");
            Assert.Equal("public static SignaturesClass Create()", method.GetFriendlySignature());
        }

        [Fact]
        public void StaticProperty()
        {
            var property = TestAssemblyProvider.GetType(typeof(SignaturesClass)).Properties.First(x => x.Name == "Count");
            Assert.Equal("public static int Count { get; set; }", property.GetFriendlySignature());
        }

        [Fact]
        public void OutParameter()
        {
            var method = TestAssemblyProvider.GetType(typeof(SignaturesClass)).GetNamedMethods().First(x => x.Name == "TryCreate");

            Assert.Equal("TryCreate(int, out SignaturesClass)", method.GetFriendlyName());
            Assert.Equal("public static bool TryCreate(int count, out SignaturesClass result)", method.GetFriendlySignature());
        }

        [Fact]
        public void Constructor()
        {
            var constructor = TestAssemblyProvider.GetType(typeof(SignaturesClass)).GetConstructors().First();
            Assert.Equal("public SignaturesClass(int count)", constructor.GetFriendlySignature());
        }

        [Fact]
        public void EnumDeclaration()
        {
            var type = TestAssemblyProvider.GetType(typeof(SignatureKind));
            Assert.Equal("public enum SignatureKind", type.GetFriendlySignature(MemberFriendlySignatureOptions.Full));
        }

        [Fact]
        public void AdditionOperator()
        {
            var method = TestAssemblyProvider.GetType(typeof(SignaturesClass)).GetNamedMethods().First(x => x.Name == "op_Addition");

            Assert.Equal("operator +(SignaturesClass, SignaturesClass)", method.GetFriendlyName());
            Assert.Equal("public static SignaturesClass operator +(SignaturesClass left, SignaturesClass right)", method.GetFriendlySignature());
        }

        [Fact]
        public void ImplicitConversionOperator()
        {
            var method = TestAssemblyProvider.GetType(typeof(SignaturesClass)).GetNamedMethods().First(x => x.Name == "op_Implicit");

            Assert.Equal("implicit operator SignaturesClass(int)", method.GetFriendlyName());
            Assert.Equal("public static implicit operator SignaturesClass(int count)", method.GetFriendlySignature());
        }

        [Fact]
        public void EnumValues()
        {
            var type = TestAssemblyProvider.GetType(typeof(SignatureKind));

            Assert.Equal(0, type.Fields.First(x => x.Name == "Simple").EnumInitialValue);
            Assert.Equal(1, type.Fields.First(x => x.Name == "Generic").EnumInitialValue);
        }
    }
}
