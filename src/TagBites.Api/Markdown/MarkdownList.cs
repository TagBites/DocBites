using System.Collections.Generic;

namespace TagBites.Markdown
{
    public class MarkdownList : MarkdownElement
    {
        protected virtual bool IsOrdered => false;
        protected virtual bool IsCheckList => false;

        public List<MarkdownListElement> Elements { get; } = new List<MarkdownListElement>();


        public MarkdownListElement AddElement(string text)
        {
            var element = new MarkdownListElement(text);
            Elements.Add(element);
            return element;
        }

        protected internal override void Resolve(MarkdownStringBuilder builder)
        {
            for (var i = 0; i < Elements.Count; i++)
            {
                var element = Elements[i];

                if (i > 0)
                    builder.AppendLine();

                if (IsOrdered)
                {
                    builder.Append((i + 1).ToString());
                    builder.Append(". ");
                }
                else
                    builder.Append("- ");

                if (IsCheckList)
                    builder.Append((element as MarkdownCheckListElement)?.IsChecked == true ? "[x] " : "[ ] ");

                builder.PushIndent();
                element.Resolve(builder);
            }
        }
    }
}
