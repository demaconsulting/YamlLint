// Copyright (c) DEMA Consulting
// 
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
// 
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
// 
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using DemaConsulting.YamlLint.Rules;

namespace DemaConsulting.YamlLint.Tests.Rules;

/// <summary>
///     Unit tests for <see cref="ScalarQuoting"/>.
/// </summary>
/// <remarks>
///     The expected decisions are those that yamllint 1.38 makes for the same strings under
///     <c>required: only-when-needed</c>: a string that yamllint reports as redundantly quoted does not need quotes.
///     The tests pin the decision of the helper that a fixer uses to add or remove quotes without changing a value.
/// </remarks>
public class ScalarQuotingTests
{
    /// <summary>
    ///     Validates that texts that load as a string and read back as one plain scalar need no quotes.
    /// </summary>
    [Theory]
    [InlineData("x")]
    [InlineData("x y")]
    [InlineData("x  y")]
    [InlineData("a:b")]
    [InlineData("a :b")]
    [InlineData("a#b")]
    [InlineData("-a")]
    [InlineData("?a")]
    [InlineData(":a")]
    [InlineData("a'b")]
    [InlineData("a\"b")]
    [InlineData("...")]
    [InlineData("---")]
    [InlineData("a ...")]
    [InlineData("a\\b")]
    [InlineData("\u00E9")]
    [InlineData("\u65E5\u672C")]
    [InlineData("a\u00A0b")]
    [InlineData("\U0001F600")]
    [InlineData("\u3000a")]
    [InlineData("\uFEFFa")]
    [InlineData("y")]
    [InlineData("n")]
    [InlineData("nUll")]
    [InlineData("1e3")]
    [InlineData("1E3")]
    [InlineData("0O7")]
    [InlineData("08")]
    [InlineData("09")]
    public void ScalarQuoting_RequiresQuotes_PlainReadableString_ReturnsFalseInBlockAndFlow(string value)
    {
        // Arrange: a string that no rule of YAML 1.1 turns into another type and that a scanner reads back unchanged

        // Act: decide in both contexts
        var inBlock = ScalarQuoting.RequiresQuotes(value, inFlow: false);
        var inFlow = ScalarQuoting.RequiresQuotes(value, inFlow: true);

        // Assert: no quotes are needed
        Assert.Multiple(
            () => Assert.False(inBlock),
            () => Assert.False(inFlow));
    }

    /// <summary>
    ///     Validates that texts that resolve to another type need quotes.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("~")]
    [InlineData("null")]
    [InlineData("Null")]
    [InlineData("NULL")]
    [InlineData("true")]
    [InlineData("True")]
    [InlineData("TRUE")]
    [InlineData("false")]
    [InlineData("yes")]
    [InlineData("No")]
    [InlineData("On")]
    [InlineData("off")]
    [InlineData("<<")]
    [InlineData("=")]
    [InlineData("0")]
    [InlineData("00")]
    [InlineData("-1")]
    [InlineData("+1")]
    [InlineData("0o7")]
    [InlineData("-0o7")]
    [InlineData("0b1")]
    [InlineData("0x1f")]
    [InlineData("1_000")]
    [InlineData("1:30")]
    [InlineData("1.5")]
    [InlineData("1.5e+3")]
    [InlineData(".5")]
    [InlineData(".inf")]
    [InlineData("-.inf")]
    [InlineData(".NaN")]
    [InlineData("2001-01-01")]
    [InlineData("2001-01-01 10:00:00")]
    [InlineData("12:30:45")]
    public void ScalarQuoting_RequiresQuotes_TextOfAnotherType_ReturnsTrueInBlockAndFlow(string value)
    {
        // Arrange: a string that is a boolean, a null, a number, a timestamp, or an indicator of YAML 1.1

        // Act: resolve it, and decide in both contexts
        var isString = ScalarQuoting.ResolvesToString(value);
        var inBlock = ScalarQuoting.RequiresQuotes(value, inFlow: false);
        var inFlow = ScalarQuoting.RequiresQuotes(value, inFlow: true);

        // Assert: the text is not a string as a plain scalar, so quotes are needed
        Assert.Multiple(
            () => Assert.False(isString),
            () => Assert.True(inBlock),
            () => Assert.True(inFlow));
    }

    /// <summary>
    ///     Validates that texts that a plain scalar cannot hold need quotes.
    /// </summary>
    [Theory]
    [InlineData("x\ty")]
    [InlineData("\tx")]
    [InlineData("x\t")]
    [InlineData("x ")]
    [InlineData("x  ")]
    [InlineData(" x")]
    [InlineData("a: b")]
    [InlineData("a #b")]
    [InlineData("#a")]
    [InlineData("- a")]
    [InlineData("- ")]
    [InlineData("-")]
    [InlineData("?")]
    [InlineData("? a")]
    [InlineData(":")]
    [InlineData("a:")]
    [InlineData("a: ")]
    [InlineData("@a")]
    [InlineData("`a")]
    [InlineData("!a")]
    [InlineData("&a")]
    [InlineData("*a")]
    [InlineData("%a")]
    [InlineData("|a")]
    [InlineData(">a")]
    [InlineData("[a")]
    [InlineData("{a")]
    [InlineData("'a")]
    [InlineData("\"a")]
    [InlineData("a\nb")]
    [InlineData("a\rb")]
    [InlineData("a\u2028b")]
    [InlineData("a\u2029b")]
    [InlineData("a\u0085b")]
    [InlineData("a\u0001b")]
    [InlineData("a\u007Fb")]
    [InlineData("a\uFFFEb")]
    public void ScalarQuoting_RequiresQuotes_TextThatIsNotPlainReadable_ReturnsTrueInBlockAndFlow(string value)
    {
        // Arrange: a string with white space at an end, a tab, a line break, a control character, or a leading indicator

        // Act: decide in both contexts
        var inBlock = ScalarQuoting.RequiresQuotes(value, inFlow: false);
        var inFlow = ScalarQuoting.RequiresQuotes(value, inFlow: true);

        // Assert: quotes are needed
        Assert.Multiple(
            () => Assert.True(inBlock),
            () => Assert.True(inFlow));
    }

    /// <summary>
    ///     Validates that the flow indicators need quotes inside a flow collection only.
    /// </summary>
    [Theory]
    [InlineData("a,b")]
    [InlineData("a, b")]
    [InlineData("a[")]
    [InlineData("a]")]
    [InlineData("a{")]
    [InlineData("a}")]
    [InlineData("a[b]")]
    public void ScalarQuoting_RequiresQuotes_FlowIndicator_NeedsQuotesInFlowOnly(string value)
    {
        // Arrange: a string with a comma or a bracket inside

        // Act: decide in both contexts
        var inBlock = ScalarQuoting.RequiresQuotes(value, inFlow: false);
        var inFlow = ScalarQuoting.RequiresQuotes(value, inFlow: true);

        // Assert: quotes are needed inside a flow collection and not in a block
        Assert.Multiple(
            () => Assert.False(inBlock),
            () => Assert.True(inFlow));
    }

    /// <summary>
    ///     Validates that a lone surrogate, which is not a character of the YAML character set, needs quotes.
    /// </summary>
    [Fact]
    public void ScalarQuoting_RequiresQuotes_LoneSurrogate_ReturnsTrue()
    {
        // Arrange: a text with a high surrogate that has no low surrogate
        const string value = "a\uD800b";

        // Act: decide
        var needed = ScalarQuoting.RequiresQuotes(value, inFlow: false);

        // Assert: quotes are needed
        Assert.True(needed);
    }

    /// <summary>
    ///     Validates that a pair of surrogates, which is one character, is accepted.
    /// </summary>
    [Fact]
    public void ScalarQuoting_CanBePlain_SurrogatePair_ReturnsTrue()
    {
        // Arrange: a text with an astral character
        const string value = "a\U0001F600b";

        // Act: decide
        var plain = ScalarQuoting.CanBePlain(value, inFlow: false);

        // Assert: the text can be written as a plain scalar
        Assert.True(plain);
    }

    /// <summary>
    ///     Validates the resolution of a plain scalar to a string under the rules of YAML 1.1.
    /// </summary>
    [Theory]
    [InlineData("x", true)]
    [InlineData("tRUE", true)]
    [InlineData("0o", true)]
    [InlineData("0o8", true)]
    [InlineData("0x", true)]
    [InlineData("1.5.5", true)]
    [InlineData("12:60", true)]
    [InlineData("-.NaN", true)]
    [InlineData("2001-01-0", true)]
    [InlineData("2001-1-1", true)]
    [InlineData("true", false)]
    [InlineData("12:5", false)]
    [InlineData("2001-1-1 1:00:00", false)]
    [InlineData("2001-01-01T10:00:00Z", false)]
    [InlineData("1,5", true)]
    [InlineData("0_7", false)]
    [InlineData("0o_7", false)]
    [InlineData("0x_", false)]
    [InlineData("1.", false)]
    [InlineData("1.e+5", false)]
    [InlineData("-.5", true)]
    [InlineData("+.INF", false)]
    [InlineData("true\n", false)]
    public void ScalarQuoting_ResolvesToString_Text_FollowsYaml11(string value, bool expected)
    {
        // Arrange: a text

        // Act: resolve it
        var isString = ScalarQuoting.ResolvesToString(value);

        // Assert: the answer follows the implicit resolvers of YAML 1.1
        Assert.Equal(expected, isString);
    }

    /// <summary>
    ///     Validates that the empty text can not be written as a plain scalar.
    /// </summary>
    [Fact]
    public void ScalarQuoting_CanBePlain_EmptyText_ReturnsFalse()
    {
        // Arrange: the empty text

        // Act: decide in both contexts
        var inBlock = ScalarQuoting.CanBePlain(string.Empty, inFlow: false);
        var inFlow = ScalarQuoting.CanBePlain(string.Empty, inFlow: true);

        // Assert: neither
        Assert.Multiple(
            () => Assert.False(inBlock),
            () => Assert.False(inFlow));
    }

    /// <summary>
    ///     Validates that a text that resolves to another type can still be written as a plain scalar.
    /// </summary>
    [Fact]
    public void ScalarQuoting_CanBePlain_TextOfAnotherType_ReturnsTrue()
    {
        // Arrange: a text that is a number, and so needs quotes as a string

        // Act: ask each question
        var plain = ScalarQuoting.CanBePlain("123", inFlow: false);
        var isString = ScalarQuoting.ResolvesToString("123");

        // Assert: the text reads back unchanged but is not a string
        Assert.Multiple(
            () => Assert.True(plain),
            () => Assert.False(isString));
    }

    /// <summary>
    ///     Validates that null arguments are rejected.
    /// </summary>
    [Fact]
    public void ScalarQuoting_Methods_NullValue_ThrowArgumentNullException()
    {
        // Arrange: no setup required

        // Act and assert: each method rejects a null value, naming it
        Assert.Equal("value", Assert.Throws<ArgumentNullException>(() => ScalarQuoting.ResolvesToString(null!)).ParamName);
        Assert.Equal("value", Assert.Throws<ArgumentNullException>(() => ScalarQuoting.CanBePlain(null!, false)).ParamName);
        Assert.Equal("value", Assert.Throws<ArgumentNullException>(() => ScalarQuoting.RequiresQuotes(null!, false)).ParamName);
        Assert.Equal("value", Assert.Throws<ArgumentNullException>(() => ScalarQuoting.IsAmbiguousInFlow(null!, false)).ParamName);
    }

    /// <summary>
    ///     Validates which plain spellings in a flow collection some loaders read differently.
    /// </summary>
    [Theory]
    [InlineData("a:b", false, false)]
    [InlineData("http://x.y/z", false, false)]
    [InlineData("plain", false, false)]
    [InlineData("", false, false)]
    [InlineData(":x", false, true)]
    [InlineData("x:", false, true)]
    [InlineData("?x", false, true)]
    [InlineData("a?b", false, true)]
    [InlineData("a:b", true, true)]
    [InlineData("plain", true, false)]
    public void ScalarQuoting_IsAmbiguousInFlow_Text_FollowsWhatLoadersRead(string value, bool isKey, bool expected)
    {
        // Arrange: a text and whether it is a key

        // Act: decide
        var ambiguous = ScalarQuoting.IsAmbiguousInFlow(value, isKey);

        // Assert: a colon at the start or end, a question mark, or a colon in a key is ambiguous
        Assert.Equal(expected, ambiguous);
    }
}
