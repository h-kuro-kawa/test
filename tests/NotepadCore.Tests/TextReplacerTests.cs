using Xunit;

namespace NotepadCore.Tests
{
    public class TextReplacerTests
    {
        [Fact]
        public void ReplaceAll_ReplacesAllOccurrences()
        {
            string result = TextReplacer.ReplaceAll("cat cat cat", "cat", "dog", true, out int count);
            Assert.Equal("dog dog dog", result);
            Assert.Equal(3, count);
        }

        [Fact]
        public void ReplaceAll_NoMatches_ReturnsOriginalAndZeroCount()
        {
            string result = TextReplacer.ReplaceAll("hello world", "xyz", "abc", true, out int count);
            Assert.Equal("hello world", result);
            Assert.Equal(0, count);
        }

        [Fact]
        public void ReplaceAll_CaseInsensitive_ReplacesRegardlessOfCase()
        {
            string result = TextReplacer.ReplaceAll("Cat cat CAT", "cat", "dog", false, out int count);
            Assert.Equal("dog dog dog", result);
            Assert.Equal(3, count);
        }

        [Fact]
        public void ReplaceAll_CaseSensitive_OnlyReplacesExactCase()
        {
            string result = TextReplacer.ReplaceAll("Cat cat CAT", "cat", "dog", true, out int count);
            Assert.Equal("Cat dog CAT", result);
            Assert.Equal(1, count);
        }

        [Fact]
        public void ReplaceAll_EmptyFind_ReturnsOriginalUnchanged()
        {
            string result = TextReplacer.ReplaceAll("hello", "", "x", true, out int count);
            Assert.Equal("hello", result);
            Assert.Equal(0, count);
        }
    }
}
