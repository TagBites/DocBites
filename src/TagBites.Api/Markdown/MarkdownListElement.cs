namespace TagBites.Markdown
{
    public class MarkdownListElement : MarkdownContentElement
    {
        public string Text { get; }

        public MarkdownListElement(string text)
        {
            Text = text;
        }


        public MarkdownListElement AddChildElement(string text)
        {
            var element = new MarkdownListElement(text);
            AddCore(element);
            return element;
        }

        protected internal override void Resolve(MarkdownStringBuilder builder)
        {
            builder.Append(Text);
            base.Resolve(builder);
        }
    }
}
