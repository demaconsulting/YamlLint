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
///     Unit tests for <see cref="SourceDocument"/> and <see cref="SourceLine"/>.
/// </summary>
public class SourceDocumentTests
{
    /// <summary>
    ///     Validates that the empty text has no lines.
    /// </summary>
    [Fact]
    public void SourceDocument_Create_EmptyText_HasNoLines()
    {
        // Arrange: the empty text
        const string text = "";

        // Act: build the document view
        var document = SourceDocument.Create(text);

        // Assert: no lines, and the text is kept as given
        Assert.Empty(document.Lines);
        Assert.Equal(text, document.Text);
    }

    /// <summary>
    ///     Validates that the lines of a document cannot be changed by casting the list to a mutable collection.
    /// </summary>
    [Fact]
    public void SourceDocument_Lines_CastToMutableCollection_CannotChangeDocument()
    {
        // Arrange: a document with two lines
        var document = SourceDocument.Create("a\nb\n");

        // Act: try to change the lines through every mutable interface the list offers
        Assert.IsNotType<List<SourceLine>>(document.Lines);
        var asList = Assert.IsType<IList<SourceLine>>(document.Lines, exactMatch: false);
        Assert.True(asList.IsReadOnly);
        Assert.Throws<NotSupportedException>(() => asList.Clear());
        Assert.Throws<NotSupportedException>(() => asList.Add(new SourceLine(3, "c", "\n")));

        // Assert: the document is unchanged
        Assert.Equal(["a", "b"], document.Lines.Select(l => l.Text));
    }

    /// <summary>
    ///     Validates that line feeds and carriage-return line feeds split lines and are kept as terminators.
    /// </summary>
    [Fact]
    public void SourceDocument_Create_LfAndCrlf_SplitsWithTerminators()
    {
        // Arrange: one line of each terminator kind
        const string text = "a\nb\r\nc\n";

        // Act: build the document view
        var document = SourceDocument.Create(text);

        // Assert: three lines with numbers, texts, and terminators
        Assert.Equal([1, 2, 3], document.Lines.Select(l => l.Number));
        Assert.Equal(["a", "b", "c"], document.Lines.Select(l => l.Text));
        Assert.Equal(["\n", "\r\n", "\n"], document.Lines.Select(l => l.Terminator));
    }

    /// <summary>
    ///     Validates that a lone carriage return is not a terminator and stays in the line text.
    /// </summary>
    [Fact]
    public void SourceDocument_Create_LoneCarriageReturn_StaysInLine()
    {
        // Arrange: a carriage return in the middle of a line and one at its end without a line feed
        const string text = "a\rb\nc\r";

        // Act: build the document view
        var document = SourceDocument.Create(text);

        // Assert: the carriage returns remain in the text of their lines
        Assert.Equal(["a\rb", "c\r"], document.Lines.Select(l => l.Text));
        Assert.Equal(["\n", ""], document.Lines.Select(l => l.Terminator));
    }

    /// <summary>
    ///     Validates that a last line without a terminator is still a line and has an empty terminator.
    /// </summary>
    [Fact]
    public void SourceDocument_Create_NoFinalNewline_LastLineHasEmptyTerminator()
    {
        // Arrange: a document without a final line feed
        var text = Yaml.LinesWithoutFinalNewline("a: 1", "b: 2");

        // Act: build the document view
        var document = SourceDocument.Create(text);

        // Assert: two lines, the second with an empty terminator
        Assert.Equal(2, document.Lines.Count);
        Assert.Equal("b: 2", document.Lines[1].Text);
        Assert.Equal(string.Empty, document.Lines[1].Terminator);
    }

    /// <summary>
    ///     Validates that text ending in a line feed has no extra empty last line.
    /// </summary>
    [Fact]
    public void SourceDocument_Create_TrailingNewline_NoExtraLine()
    {
        // Arrange: a document that ends with a line feed
        var text = Yaml.Lines("a: 1");

        // Act: build the document view
        var document = SourceDocument.Create(text);

        // Assert: exactly one line
        Assert.Single(document.Lines);
    }

    /// <summary>
    ///     Validates that blank lines are lines with empty text.
    /// </summary>
    [Fact]
    public void SourceDocument_Create_BlankLines_AreEmptyLines()
    {
        // Arrange: a document of a blank line, a CRLF blank line, and a text line
        const string text = "\n\r\na\n";

        // Act: build the document view
        var document = SourceDocument.Create(text);

        // Assert: the blank lines have empty text and keep their terminators
        Assert.Equal(["", "", "a"], document.Lines.Select(l => l.Text));
        Assert.Equal(["\n", "\r\n", "\n"], document.Lines.Select(l => l.Terminator));
    }

    /// <summary>
    ///     Validates that a null text is rejected.
    /// </summary>
    [Fact]
    public void SourceDocument_Create_NullText_ThrowsArgumentNullException()
    {
        // Arrange: no text

        // Act / Assert: creation rejects null
        Assert.Throws<ArgumentNullException>(() => SourceDocument.Create(null!));
    }

    /// <summary>
    ///     Validates that a character outside the Basic Multilingual Plane counts as one in the line length.
    /// </summary>
    [Fact]
    public void SourceLine_Length_AstralCharacter_CountsCodePoints()
    {
        // Arrange: "a" followed by a pair of surrogates (one code point) and "b"
        var text = "a" + char.ConvertFromUtf32(0x1F600) + "b\n";

        // Act: build the document view
        var line = SourceDocument.Create(text).Lines[0];

        // Assert: three code points although the text has four UTF-16 units
        Assert.Equal(4, line.Text.Length);
        Assert.Equal(3, line.Length);
    }

    /// <summary>
    ///     Validates that an unpaired surrogate counts as one code point.
    /// </summary>
    [Fact]
    public void SourceLine_Length_UnpairedSurrogate_CountsAsOne()
    {
        // Arrange: a lone low surrogate at the start and a lone high surrogate at the end
        var text = "\uDC00x\uD800";

        // Act: build the line
        var line = new SourceLine(1, text, string.Empty);

        // Assert: each unpaired surrogate counts once
        Assert.Equal(3, line.Length);
    }

    /// <summary>
    ///     Validates that a line rejects null text or terminator.
    /// </summary>
    [Fact]
    public void SourceLine_Constructor_NullArguments_ThrowsArgumentNullException()
    {
        // Arrange: valid text and terminator to pair with a null of the other

        // Act / Assert: either null argument is rejected
        Assert.Throws<ArgumentNullException>(() => new SourceLine(1, null!, "\n"));
        Assert.Throws<ArgumentNullException>(() => new SourceLine(1, "a", null!));
    }

    /// <summary>
    ///     Validates that the column counts code points before the index and allows the end of the line.
    /// </summary>
    [Fact]
    public void SourceLine_ColumnOf_AstralCharacter_CountsCodePointsBeforeIndex()
    {
        // Arrange: "a", one code point made of two UTF-16 units, and "b"
        var line = new SourceLine(1, "a" + char.ConvertFromUtf32(0x1F600) + "b", "\n");

        // Act: ask for the columns of the start, of "b", and of the end of the line
        var start = line.ColumnOf(0);
        var afterAstral = line.ColumnOf(3);
        var end = line.ColumnOf(line.Text.Length);

        // Assert: columns are 1-based and count the astral character once
        Assert.Equal(1, start);
        Assert.Equal(3, afterAstral);
        Assert.Equal(4, end);
    }

    /// <summary>
    ///     Validates that a line without surrogate pairs has the column index plus one.
    /// </summary>
    [Fact]
    public void SourceLine_ColumnOf_PlainText_IsIndexPlusOne()
    {
        // Arrange: a line of ordinary characters
        var line = new SourceLine(1, "abc", string.Empty);

        // Act and assert: each index maps to the next number
        Assert.Equal([1, 2, 3, 4], Enumerable.Range(0, 4).Select(line.ColumnOf));
    }

    /// <summary>
    ///     Validates that an index outside the line is rejected.
    /// </summary>
    [Fact]
    public void SourceLine_ColumnOf_IndexOutOfRange_ThrowsArgumentOutOfRangeException()
    {
        // Arrange: a line of three characters
        var line = new SourceLine(1, "abc", "\n");

        // Act and assert: negative and too large indexes are rejected
        Assert.Throws<ArgumentOutOfRangeException>(() => line.ColumnOf(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => line.ColumnOf(4));
    }

    /// <summary>
    ///     Validates that the start offset of each line is where the line begins in the text.
    /// </summary>
    [Fact]
    public void SourceLine_StartIndex_IsOffsetOfLineInText()
    {
        // Arrange: three lines with different terminators, the last without one
        const string text = "a\r\nbb\nc";

        // Act: build the document view
        var document = SourceDocument.Create(text);

        // Assert: each line starts after the terminator of the line before it
        Assert.Equal([0, 3, 6], document.Lines.Select(l => l.StartIndex));
        Assert.All(document.Lines, l => Assert.StartsWith(l.Text, text[l.StartIndex..], StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that an offset in the lines of a document gives its line and column.
    /// </summary>
    [Theory]
    [InlineData(0, 1, 1)]
    [InlineData(1, 1, 2)]
    [InlineData(2, 1, 3)]
    [InlineData(3, 2, 1)]
    [InlineData(5, 2, 3)]
    [InlineData(6, 3, 1)]
    public void SourceDocument_GetPosition_OffsetInText_GivesLineAndColumn(int index, int line, int column)
    {
        // Arrange: two lines that end with a line feed, so the end of the text starts a third line
        var document = SourceDocument.Create("ab\ncd\n");

        // Act: convert the offset
        var position = document.GetPosition(index);

        // Assert: the line and column are 1-based, and the offset is kept
        Assert.Equal(new SourcePosition(index, line, column), position);
    }

    /// <summary>
    ///     Validates that an offset inside a carriage return and line feed gives the column after the line text.
    /// </summary>
    [Theory]
    [InlineData(2, 1, 3)]
    [InlineData(3, 1, 3)]
    [InlineData(4, 2, 1)]
    [InlineData(6, 2, 3)]
    public void SourceDocument_GetPosition_InsideCrlfTerminator_GivesColumnAfterLineText(int index, int line, int column)
    {
        // Arrange: two lines, the first with a carriage return and line feed and the second without terminator
        var document = SourceDocument.Create("ab\r\ncd");

        // Act: convert the offset
        var position = document.GetPosition(index);

        // Assert: the terminator maps to the end of its line, and the end of text is after the last character
        Assert.Equal(new SourcePosition(index, line, column), position);
    }

    /// <summary>
    ///     Validates that the end of text without a final line break is just after the last character.
    /// </summary>
    [Fact]
    public void SourceDocument_GetPosition_EndOfTextWithoutFinalLineBreak_IsAfterLastCharacter()
    {
        // Arrange: a single line without terminator
        var document = SourceDocument.Create("abc");

        // Act: convert the end offset
        var position = document.GetPosition(3);

        // Assert: line 1, just after the last character
        Assert.Equal(new SourcePosition(3, 1, 4), position);
    }

    /// <summary>
    ///     Validates that the empty text has the position line 1, column 1.
    /// </summary>
    [Fact]
    public void SourceDocument_GetPosition_EmptyText_IsLineOneColumnOne()
    {
        // Arrange: the empty document
        var document = SourceDocument.Create(string.Empty);

        // Act: convert the only valid offset
        var position = document.GetPosition(0);

        // Assert: line 1, column 1
        Assert.Equal(new SourcePosition(0, 1, 1), position);
    }

    /// <summary>
    ///     Validates that the column of a position counts a character outside the Basic Multilingual Plane once.
    /// </summary>
    [Fact]
    public void SourceDocument_GetPosition_AstralCharacter_CountsCodePoints()
    {
        // Arrange: a line with an astral character before the character of interest
        var document = SourceDocument.Create("\U0001F600b\n");

        // Act: convert the offset of "b", which is after the two UTF-16 units of the astral character
        var position = document.GetPosition(2);

        // Assert: the column is 2 and the offset is 2
        Assert.Equal(new SourcePosition(2, 1, 2), position);
    }

    /// <summary>
    ///     Validates that an offset outside the text is rejected.
    /// </summary>
    [Fact]
    public void SourceDocument_GetPosition_OffsetOutOfRange_ThrowsArgumentOutOfRangeException()
    {
        // Arrange: a document of three characters
        var document = SourceDocument.Create("abc");

        // Act and assert: negative and too large offsets are rejected
        Assert.Throws<ArgumentOutOfRangeException>(() => document.GetPosition(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => document.GetPosition(4));
    }

    /// <summary>
    ///     Validates that the token view is the same instance every time and that parallel callers share it.
    /// </summary>
    [Fact]
    public void SourceDocument_Tokens_SameInstanceEveryTime()
    {
        // Arrange: a document that is read by many threads at once
        var document = SourceDocument.Create(Yaml.Lines("a: 1", "b: [x, y]"));

        // Act: ask for the token view repeatedly and in parallel
        var first = document.Tokens;
        var results = new TokenStream[16];
        Parallel.For(0, results.Length, i => results[i] = document.Tokens);

        // Assert: every call returned the instance that the first call created
        Assert.All(results, r => Assert.Same(first, r));
        Assert.Same(first, document.Tokens);
    }

    /// <summary>
    ///     Validates that the first access to the token view from many threads at once creates one instance that
    ///     every caller receives, without an initialization failure.
    /// </summary>
    [Fact]
    public void SourceDocument_Tokens_ConcurrentFirstAccess_SharesOneInstance()
    {
        // Arrange: a document whose token view is not read yet, and a barrier that releases all threads together
        const int threadCount = 16;
        var document = SourceDocument.Create(Yaml.Lines("a: 1", "b: [x, y]", "c: 'z'"));
        var results = new TokenStream?[threadCount];
        var failures = new Exception?[threadCount];
        using var barrier = new Barrier(threadCount);
        var threads = Enumerable.Range(0, threadCount).Select(index => new Thread(() =>
        {
            try
            {
                // Every thread waits here until all are ready, so that all of them make the first access
                barrier.SignalAndWait();
                results[index] = document.Tokens;
            }
            catch (Exception exception)
            {
                failures[index] = exception;
            }
        })).ToList();

        // Act: start the threads and wait for all of them, with a bound so that a deadlock fails the test
        foreach (var thread in threads)
        {
            thread.Start();
        }

        var allFinished = threads.All(thread => thread.Join(TimeSpan.FromSeconds(30)));

        // Assert: no thread failed, and all threads share the instance that later access returns
        Assert.True(allFinished, "The threads did not finish within 30 seconds.");
        Assert.All(failures, failure => Assert.Null(failure));
        Assert.All(results, result => Assert.NotNull(result));
        Assert.All(results, result => Assert.Same(document.Tokens, result));
    }
}
