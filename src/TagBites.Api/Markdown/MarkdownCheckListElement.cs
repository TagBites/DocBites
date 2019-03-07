namespace TagBites.Markdown
{
    public class MarkdownCheckListElement : MarkdownListElement
    {
        public bool IsChecked { get; }

        public MarkdownCheckListElement(bool isChecked, string text)
            : base(text)
        {
            IsChecked = isChecked;
        }


        public MarkdownCheckListElement AddChildElement(bool isChecked, string text)
        {
            var element = new MarkdownCheckListElement(isChecked, text);
            AddCore(element);
            return element;
        }
    }
}
