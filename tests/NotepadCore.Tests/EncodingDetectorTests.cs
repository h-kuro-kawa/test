using System.Text;
using Xunit;

namespace NotepadCore.Tests
{
    public class EncodingDetectorTests
    {
        [Fact]
        public void Detect_Utf8Bom_ReturnsUtf8WithBomLength3()
        {
            byte[] bytes = { 0xEF, 0xBB, 0xBF, 0x41, 0x42 };
            var enc = EncodingDetector.Detect(bytes, out int bomLength);
            Assert.Equal(3, bomLength);
            Assert.IsType<UTF8Encoding>(enc);
        }

        [Fact]
        public void Detect_Utf16Le_ReturnsUnicodeWithBomLength2()
        {
            byte[] bytes = { 0xFF, 0xFE, 0x41, 0x00 };
            var enc = EncodingDetector.Detect(bytes, out int bomLength);
            Assert.Equal(2, bomLength);
            Assert.Equal(Encoding.Unicode, enc);
        }

        [Fact]
        public void Detect_Utf16Be_ReturnsBigEndianUnicodeWithBomLength2()
        {
            byte[] bytes = { 0xFE, 0xFF, 0x00, 0x41 };
            var enc = EncodingDetector.Detect(bytes, out int bomLength);
            Assert.Equal(2, bomLength);
            Assert.Equal(Encoding.BigEndianUnicode, enc);
        }

        [Fact]
        public void Detect_NoBom_ReturnsDefaultWithBomLength0()
        {
            byte[] bytes = { 0x41, 0x42, 0x43 };
            var enc = EncodingDetector.Detect(bytes, out int bomLength);
            Assert.Equal(0, bomLength);
            Assert.Equal(Encoding.Default, enc);
        }

        [Fact]
        public void Label_ReturnsExpectedNames()
        {
            Assert.Equal("UTF-8", EncodingDetector.Label(new UTF8Encoding(false)));
            Assert.Equal("UTF-16 LE", EncodingDetector.Label(Encoding.Unicode));
            Assert.Equal("UTF-16 BE", EncodingDetector.Label(Encoding.BigEndianUnicode));
            Assert.Equal("ANSI", EncodingDetector.Label(Encoding.ASCII));
        }
    }
}
