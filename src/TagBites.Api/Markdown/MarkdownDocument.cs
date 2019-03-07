namespace TagBites.Markdown
{
    public class MarkdownDocument : MarkdownContentElement
    {
        public MarkdownDocument WithHeader(int level, string text)
        {
            AddHeader(level, text);
            return this;
        }
        public MarkdownHeader AddHeader(int level, string text) => AddCore(new MarkdownHeader(level, text));
    }
}
