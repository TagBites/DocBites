using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TagBites.Markdown
{
    public class MarkdownDocumentHeader
    {
        private readonly IDictionary<string, string> _metadata;

        public string Uid => this["uid"];
        public string Title => this["title"];

        public string this[string name] => _metadata.TryGetValue(name, out var v) ? v : null;

        public MarkdownDocumentHeader(IDictionary<string, string> metadata)
        {
            _metadata = metadata ?? throw new ArgumentNullException(nameof(metadata));
        }
    }
}
