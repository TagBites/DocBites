using System;

namespace TagBites
{
    internal static class StringExtensions
    {
        public static int IndexOfWithSingleBackquotesIgnore(this string value, string what, int startIndex = 0)
        {
            if (string.IsNullOrEmpty(what))
                throw new ArgumentException("Value cannot be null or empty.", nameof(what));

            var quotes = false;
            var stop = value.Length - what.Length;

            for (var i = startIndex; i <= stop; i++)
            {
                if (value[i] == '\\')
                    ++i; // TODO MT ?
                else if (value[i] == '`')
                    quotes = !quotes;
                else if (!quotes)
                {
                    var ok = true;

                    for (var j = 0; j < what.Length; j++)
                        if (i + j >= value.Length || value[i + j] != what[j])
                        {
                            ok = false;
                            break;
                        }

                    if (ok)
                        return i;
                }
            }

            return -1;
        }
    }
}
