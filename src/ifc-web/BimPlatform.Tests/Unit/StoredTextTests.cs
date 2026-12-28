using BimPlatform.Application.ModelVersions.Rules;
using FluentAssertions;

namespace BimPlatform.Tests.Unit;

public class StoredTextTests
{
    [Theory]
    [InlineData(null, null)]
    [InlineData("", "")]
    [InlineData("abcd", "abcd")]
    [InlineData("abcde", "abcd")]
    [InlineData("a\0b\0cde", "abcd")]
    [InlineData("\0", "")]
    [InlineData("abc\U0001F3E0", "abc")]
    [InlineData("ab\U0001F3E0c", "ab\U0001F3E0")]
    public void Text_is_cut_to_whole_characters(string? text, string? expected)
        => StoredText.Clean(text, 4).Should().Be(expected);

    [Fact]
    public void Half_characters_are_replaced()
        => StoredText.Clean("a\uD83Cb\uDFE0", 10).Should().Be("a\uFFFDb\uFFFD");

    [Fact]
    public void A_half_character_at_the_end_is_dropped_only_with_the_cut()
        => StoredText.Clean("ab\uD83C", 10).Should().StartWith("ab").And.NotContain("\uD83C");
}
