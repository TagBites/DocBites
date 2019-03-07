using System;

namespace TagBites.Markdown
{
    public class MarkdownParagraph : MarkdownElement
    {
        public string Text { get; }

        public MarkdownParagraph(string text)
        {
            if (text == null)
                throw new ArgumentNullException(nameof(text));

            Text = text;
        }


        protected internal override void Resolve(MarkdownStringBuilder builder)
        {
            builder.Append(Text);
        }
    }
}
