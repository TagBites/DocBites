using System.Text;

namespace TagBites.Reflection
{
    public class AssemblyReferenceModel
    {
        public string Name { get; }
        public string Version { get; }

        internal AssemblyReferenceModel(string name, string version)
        {
            Name = name;
            Version = version;
        }


        public override string ToString()
        {
            var sb = new StringBuilder();

            sb.Append(Name);

            if (!string.IsNullOrEmpty(Version))
            {
                sb.Append(", Version=");
                sb.Append(Version);
            }

            return sb.ToString();
        }
    }
}
