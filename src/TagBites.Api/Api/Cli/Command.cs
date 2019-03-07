using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;

namespace TagBites.Api.Cli
{
    abstract class Command
    {
        public void Execute()
        {
            foreach (var property in GetType().GetProperties())
                if (property.GetCustomAttribute<RequiredAttribute>() != null)
                    if (string.IsNullOrEmpty(property.GetValue(this)?.ToString()))
                    {
                        throw new Exception("Missing argument");
                    }

            ExecuteCore();
        }
        protected abstract void ExecuteCore();

        [AttributeUsage(AttributeTargets.Property)]
        protected class RequiredAttribute : Attribute
        {

        }
    }
}
