namespace TagBites.Api.Tests.Assembly
{
    public class SignaturesClass(int count)
    {
        public static int Count { get; set; }
        public SignatureKind Kind { get; set; } = count > 0 ? SignatureKind.Generic : SignatureKind.Simple;


        public static SignaturesClass Create() => new(0);
        public static bool TryCreate(int count, out SignaturesClass result)
        {
            result = new SignaturesClass(count);
            return true;
        }

        public static SignaturesClass operator +(SignaturesClass left, SignaturesClass right) => left;
        public static implicit operator SignaturesClass(int count) => new(count);
    }

    public enum SignatureKind
    {
        Simple = 0,
        Generic = 1
    }
}
