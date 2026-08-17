using System;
using System.Text;

namespace NotepadCore
{
    public static class TextReplacer
    {
        public static string ReplaceAll(string text, string find, string replace, bool matchCase, out int count)
        {
            count = 0;
            if (string.IsNullOrEmpty(find)) return text;

            StringComparison comparison = matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            StringBuilder result = new StringBuilder();
            int pos = 0;
            while (true)
            {
                int idx = text.IndexOf(find, pos, comparison);
                if (idx < 0)
                {
                    result.Append(text.Substring(pos));
                    break;
                }
                result.Append(text.Substring(pos, idx - pos));
                result.Append(replace);
                pos = idx + find.Length;
                count++;
            }
            return result.ToString();
        }
    }
}
