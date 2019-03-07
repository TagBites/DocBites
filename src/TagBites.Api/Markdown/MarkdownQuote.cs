namespace TagBites.Markdown
{
    public class MarkdownQuote : MarkdownElement
    {
        public string Text { get; }

        public MarkdownQuote(string text)
        {
            Text = text;
        }


        protected internal override void Resolve(MarkdownStringBuilder builder)
        {
            builder.Append("> ");
            builder.Append(Text);
        }
    }
}
