using System.Text;

namespace NotepadCore
{
    public static class EncodingDetector
    {
        public static Encoding Detect(byte[] bytes, out int bomLength)
        {
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            {
                bomLength = 3;
                return new UTF8Encoding(true);
            }
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            {
                bomLength = 2;
                return Encoding.Unicode;
            }
            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
            {
                bomLength = 2;
                return Encoding.BigEndianUnicode;
            }
            bomLength = 0;
            return Encoding.Default;
        }

        public static string Label(Encoding encoding)
        {
            if (encoding is UTF8Encoding) return "UTF-8";
            if (Equals(encoding, Encoding.Unicode)) return "UTF-16 LE";
            if (Equals(encoding, Encoding.BigEndianUnicode)) return "UTF-16 BE";
            return "ANSI";
        }
    }
}
