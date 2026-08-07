namespace DocBites.Reflection
{
    public class AssemblyDocumentationParameter(string name, string description)
    {
        public string Name { get; } = name;
        public string Description { get; } = description;
    }
}