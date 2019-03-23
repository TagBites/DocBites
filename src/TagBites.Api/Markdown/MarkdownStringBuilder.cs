using System;
using System.Collections.Generic;
using System.Text;

namespace TagBites.Markdown
{
    public class MarkdownStringBuilder
    {
        private readonly Stack<int> m_indents = new Stack<int>();

        private StringBuilder StringBuilder { get; }
        public int Indent { get; private set; }
        public int Length => StringBuilder.Length;

        public bool CleanTextMode { get; }

        public MarkdownStringBuilder(bool cleanTextMode)
            : this(new StringBuilder(), cleanTextMode)
        { }
        public MarkdownStringBuilder(StringBuilder stringBuilder, bool cleanTextMode)
        {
            StringBuilder = stringBuilder;
            CleanTextMode = cleanTextMode;
        }


        public void PushIndent()
        {
            var indent = 0;
            for (var i = StringBuilder.Length - 1; i >= 0; i--)
                if (StringBuilder[i] == '\n')
                {
                    indent = StringBuilder.Length - 1 - i;
                    break;
                }

            m_indents.Push(indent);
        }
        public void PushIndent(int indent)
        {
            if (indent < 0)
                throw new ArgumentOutOfRangeException(nameof(indent));
            m_indents.Push(indent);
        }
        public void PopIndent() => Indent = m_indents.Pop();

        public void Append(char value)
        {
            if (value == '\n')
                AppendLine();
            else
                StringBuilder.Append(value);
        }
        public void Append(string value)
        {
            var lines = value.Split('\n');

            for (var i = 0; i < lines.Length; i++)
            {
                if (i > 0)
                    AppendLine();

                StringBuilder.Append(lines[i]);
            }
        }
        public void Append(char value, int count)
        {
            if (value == '\n')
            {
                for (var i = 0; i < count; i++)
                    AppendLine();
            }
            else
            {
                for (var i = 0; i < count; i++)
                    StringBuilder.Append(value);
            }
        }
        public void AppendSpaces(int count) => Append(' ', count);
        public void AppendLine()
        {
            for (var i = 0; i < Indent; i++)
                StringBuilder.Append(' ');

            StringBuilder.Append("\n");
        }

        public override string ToString() => StringBuilder.ToString();
    }
}
