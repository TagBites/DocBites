namespace TagBites.Reflection
{
    public class AssemblyDocumentationException(string type, string description)
    {
        public string Type { get; } = type;
        public string Description { get; } = description;


        public override string ToString() => Type;
    }
}
