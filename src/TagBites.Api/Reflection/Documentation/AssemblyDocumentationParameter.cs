using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace TagBites.Reflection
{
    public class AssemblyDocumentationParameter
    {
        public string Name { get; }
        public string Description { get; }

        public AssemblyDocumentationParameter(string name, string description)
        {
            Name = name;
            Description = description;
        }
    }
}