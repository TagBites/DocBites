namespace TagBites.Markdown
{
    public abstract class MarkdownElement
    {
        protected internal abstract void Resolve(MarkdownStringBuilder builder);

        public override string ToString()
        {
            var sb = new MarkdownStringBuilder();
            Resolve(sb);
            return sb.ToString();
        }
    }
}
