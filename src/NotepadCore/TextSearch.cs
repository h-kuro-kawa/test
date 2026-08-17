using System;

namespace NotepadCore
{
    public static class TextSearch
    {
        public static int FindNext(string haystack, int selectionStart, int selectionLength, string needle, bool matchCase, bool searchUp)
        {
            if (string.IsNullOrEmpty(needle)) return -1;
            StringComparison comparison = matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

            if (!searchUp)
            {
                int start = selectionStart + selectionLength;
                if (start > haystack.Length) start = haystack.Length;
                return haystack.IndexOf(needle, start, comparison);
            }

            int searchEnd = selectionStart;
            if (searchEnd <= 0) return -1;
            return haystack.Substring(0, searchEnd).LastIndexOf(needle, comparison);
        }
    }
}
