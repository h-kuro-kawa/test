using Xunit;

namespace NotepadCore.Tests
{
    public class TextSearchTests
    {
        [Fact]
        public void FindNext_SearchDown_FindsFirstOccurrence()
        {
            int idx = TextSearch.FindNext("hello world hello", 0, 0, "hello", true, false);
            Assert.Equal(0, idx);
        }

        [Fact]
        public void FindNext_SearchDown_StartsAfterSelection()
        {
            int idx = TextSearch.FindNext("hello world hello", 0, 5, "hello", true, false);
            Assert.Equal(12, idx);
        }

        [Fact]
        public void FindNext_SearchUp_FindsPreviousOccurrence()
        {
            int idx = TextSearch.FindNext("hello world hello", 12, 0, "hello", true, true);
            Assert.Equal(0, idx);
        }

        [Fact]
        public void FindNext_NotFound_ReturnsMinusOne()
        {
            int idx = TextSearch.FindNext("hello world", 0, 0, "xyz", true, false);
            Assert.Equal(-1, idx);
        }

        [Fact]
        public void FindNext_CaseInsensitive_MatchesDifferentCase()
        {
            int idx = TextSearch.FindNext("Hello World", 0, 0, "hello", false, false);
            Assert.Equal(0, idx);
        }

        [Fact]
        public void FindNext_CaseSensitive_DoesNotMatchDifferentCase()
        {
            int idx = TextSearch.FindNext("Hello World", 0, 0, "hello", true, false);
            Assert.Equal(-1, idx);
        }

        [Fact]
        public void FindNext_EmptyNeedle_ReturnsMinusOne()
        {
            int idx = TextSearch.FindNext("hello", 0, 0, "", true, false);
            Assert.Equal(-1, idx);
        }
    }
}
