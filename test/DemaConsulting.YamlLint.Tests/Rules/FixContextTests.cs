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
using DemaConsulting.YamlLint.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tests.Rules;

/// <summary>
///     Unit tests for <see cref="FixContext"/>.
/// </summary>
public class FixContextTests
{
    /// <summary>
    ///     Validates that the default context writes line feeds.
    /// </summary>
    [Fact]
    public void FixContext_Default_NewLine_IsLineFeed()
    {
        // Arrange: nothing

        // Act: read the default
        var context = FixContext.Default;

        // Assert: a line feed
        Assert.Equal("\n", context.NewLine);
    }

    /// <summary>
    ///     Validates that the default context is one shared instance.
    /// </summary>
    [Fact]
    public void FixContext_Default_Twice_IsTheSameInstance()
    {
        // Arrange and act: read the default twice
        var first = FixContext.Default;
        var second = FixContext.Default;

        // Assert: one instance
        Assert.Same(first, second);
    }

    /// <summary>
    ///     Validates that the terminator of the first terminated line is the new line of the context.
    /// </summary>
    [Theory]
    [InlineData("a: 1\nb: 2\n", "\n")]
    [InlineData("a: 1\r\nb: 2\r\n", "\r\n")]
    [InlineData("a: 1\r\nb: 2\n", "\r\n")]
    [InlineData("a: 1\nb: 2\r\n", "\n")]
    [InlineData("\r\n", "\r\n")]
    [InlineData("\n", "\n")]
    [InlineData("a: 1\r\nb: 2", "\r\n")]
    public void FixContext_For_TerminatedLines_UsesTheFirstTerminator(string text, string expected)
    {
        // Arrange: a document whose first terminator is the expected one
        var document = SourceDocument.Create(text);

        // Act: create the context
        var context = FixContext.For(document);

        // Assert: the first terminator wins, even when later lines end differently
        Assert.Equal(expected, context.NewLine);
    }

    /// <summary>
    ///     Validates that a document without any terminator gets the line feed.
    /// </summary>
    [Fact]
    public void FixContext_For_NoTerminator_UsesLineFeed()
    {
        // Arrange: one line without a terminator
        var document = SourceDocument.Create("a: 1");

        // Act: create the context
        var context = FixContext.For(document);

        // Assert: the default
        Assert.Equal("\n", context.NewLine);
    }

    /// <summary>
    ///     Validates that an empty document gets the line feed.
    /// </summary>
    [Fact]
    public void FixContext_For_EmptyDocument_UsesLineFeed()
    {
        // Arrange: the empty text, which has no line
        var document = SourceDocument.Create(string.Empty);

        // Act: create the context
        var context = FixContext.For(document);

        // Assert: the default
        Assert.Equal(FixContext.Default.NewLine, context.NewLine);
    }

    /// <summary>
    ///     Validates that a lone carriage return does not count as a terminator.
    /// </summary>
    [Fact]
    public void FixContext_For_LoneCarriageReturnOnly_UsesLineFeed()
    {
        // Arrange: a document in which a carriage return is not followed by a line feed
        var document = SourceDocument.Create("a: 1\rb: 2");

        // Act: create the context
        var context = FixContext.For(document);

        // Assert: no line is terminated, so the default applies
        Assert.Equal("\n", context.NewLine);
    }

    /// <summary>
    ///     Validates that a null document is rejected.
    /// </summary>
    [Fact]
    public void FixContext_For_NullDocument_ThrowsArgumentNullException()
    {
        // Arrange: no document

        // Act and assert: the parameter is named
        var exception = Assert.Throws<ArgumentNullException>(() => FixContext.For(null!));
        Assert.Equal("document", exception.ParamName);
    }

    /// <summary>
    ///     Validates that a context built by hand keeps the given new line.
    /// </summary>
    [Fact]
    public void FixContext_Constructor_NewLine_IsKept()
    {
        // Arrange and act: create a context for carriage return and line feed
        var context = new FixContext("\r\n");

        // Assert: kept
        Assert.Equal("\r\n", context.NewLine);
    }

    /// <summary>
    ///     Validates that the context is used by a rule: the same text is fixed with the terminator of the context.
    /// </summary>
    [Fact]
    public void FixContext_For_UsedByRule_WritesTheDocumentsTerminator()
    {
        // Arrange: a document with carriage return and line feed that lacks the final terminator
        var text = Yaml.LinesCrlf("a: 1") + "b: 2";
        var context = FixContext.For(SourceDocument.Create(text));

        // Act: fix with the rule that appends the terminator
        var fixedText = RuleFixing.Fixed(NewLineAtEndOfFileRule.Descriptor, text, context);

        // Assert: the appended terminator is carriage return and line feed
        Assert.Equal(Yaml.LinesCrlf("a: 1", "b: 2"), fixedText);
    }
}
