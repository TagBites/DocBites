namespace TagBites.Markdown
{
    public class MarkdownHeader : MarkdownContentElement
    {
        public int Level { get; }
        public string Text { get; }

        public MarkdownHeader(int level, string text)
        {
            Level = level;
            Text = text;
        }


        protected internal override void Resolve(MarkdownStringBuilder builder)
        {
            for (var i = 0; i < Level; i++)
                builder.Append('#');

            builder.Append(' ');
            builder.Append(Text);
        }
    }
}
