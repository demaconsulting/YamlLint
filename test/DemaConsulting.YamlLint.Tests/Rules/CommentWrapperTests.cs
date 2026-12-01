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

using DemaConsulting.YamlLint.Fixing;
using DemaConsulting.YamlLint.Rules;
using DemaConsulting.YamlLint.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tests.Rules;

/// <summary>
///     Unit tests for <see cref="CommentWrapper"/>.
/// </summary>
/// <remarks>
///     The wrapper plans the edit for one line that is part of a comment paragraph. The tests call it for the line
///     that is too long and compare the text after the edit with the expected text.
/// </remarks>
public class CommentWrapperTests
{
    /// <summary>
    ///     Plans the edit for a line of a text.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="lineNumber">The 1-based number of the line to wrap.</param>
    /// <param name="max">The maximum line length.</param>
    /// <param name="newLine">The line terminator written between new lines.</param>
    /// <returns>The edit, or <see langword="null"/> when nothing is to be done.</returns>
    private static TextEdit? Plan(string text, int lineNumber, int max, string newLine = "\n")
    {
        var document = SourceDocument.Create(text);
        var own = document.Tokens.Comments.Where(c => !c.IsInline).ToDictionary(c => c.Start.Line);
        return CommentWrapper.Plan(document, own, document.Lines[lineNumber - 1], max, newLine);
    }

    /// <summary>
    ///     Wraps a line and returns the text after the edit, or the unchanged text when there is no edit.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="lineNumber">The 1-based number of the line to wrap.</param>
    /// <param name="max">The maximum line length.</param>
    /// <param name="newLine">The line terminator written between new lines.</param>
    /// <returns>The text after the edit.</returns>
    private static string Wrap(string text, int lineNumber, int max, string newLine = "\n")
    {
        var edit = Plan(text, lineNumber, max, newLine);
        return edit is null ? text : TextEditor.Apply(text, [edit.Value]);
    }

    /// <summary>
    ///     Validates that a comment that fits is not changed.
    /// </summary>
    [Theory]
    [InlineData("# aaa bbb\nkey: 1\n", 10)]
    [InlineData("# aaa bbb\nkey: 1\n", 9)]
    [InlineData("    # aaa bbb\n", 13)]
    public void CommentWrapper_Plan_CommentThatFits_ReturnsNull(string text, int max)
    {
        // Arrange: a comment line whose length is not above the limit

        // Act: plan the edit
        var edit = Plan(text, 1, max);

        // Assert: nothing to do
        Assert.Null(edit);
    }

    /// <summary>
    ///     Validates that a long comment is broken at the last space that keeps the line within the limit.
    /// </summary>
    [Theory]
    [InlineData("# aaa bbb ccc ddd\nkey: 1\n", 10, "# aaa bbb\n# ccc ddd\nkey: 1\n")]
    [InlineData("# aaa bbb ccc ddd\nkey: 1\n", 9, "# aaa bbb\n# ccc ddd\nkey: 1\n")]
    [InlineData("# aaa bbb ccc ddd\nkey: 1\n", 8, "# aaa\n# bbb\n# ccc\n# ddd\nkey: 1\n")]
    [InlineData("# aaa bbb ccc ddd\nkey: 1\n", 13, "# aaa bbb ccc\n# ddd\nkey: 1\n")]
    public void CommentWrapper_Plan_LongComment_BreaksAtTheLastSpaceThatFits(string text, int max, string expected)
    {
        // Arrange: a comment of four words followed by content

        // Act: wrap line 1
        var wrapped = Wrap(text, 1, max);

        // Assert: every new line starts with the prefix and fits the limit
        Assert.Equal(expected, wrapped);
    }

    /// <summary>
    ///     Validates that the text that does not fit flows into the following lines of the same paragraph.
    /// </summary>
    [Fact]
    public void CommentWrapper_Plan_FollowingCommentLines_ReceiveTheOverflow()
    {
        // Arrange: a long comment line followed by two lines of the same paragraph and by content
        var text = Yaml.Lines("# aaa bbb ccc ddd", "# eee", "# fff ggg", "key: 1");

        // Act: wrap line 1
        var wrapped = Wrap(text, 1, 10);

        // Assert: the words are filled again over all three lines
        Assert.Equal(Yaml.Lines("# aaa bbb", "# ccc ddd", "# eee fff", "# ggg", "key: 1"), wrapped);
    }

    /// <summary>
    ///     Validates that the flow stops at the first line that takes the overflow without overflowing itself, and
    ///     that the following comment lines are not touched.
    /// </summary>
    [Fact]
    public void CommentWrapper_Plan_NextLineFits_StopsThere()
    {
        // Arrange: the overflow of the first line fits into the second line; a third line follows
        var text = Yaml.Lines("# aaaa bbbb cccc", "# d", "# eeee ffff gggg");

        // Act: wrap line 1
        var edit = Plan(text, 1, 12);

        // Assert: the edit covers the first two lines only, and the third line stays as it was
        Assert.NotNull(edit);
        Assert.Equal(Yaml.Lines("# aaaa bbbb", "# cccc d", "# eeee ffff gggg"), TextEditor.Apply(text, [edit.Value]));
    }

    /// <summary>
    ///     Validates that a line that is only a number sign ends the paragraph, so that nothing flows over it.
    /// </summary>
    [Fact]
    public void CommentWrapper_Plan_BareNumberSign_EndsTheParagraph()
    {
        // Arrange: a long comment line, a bare number sign, and a comment after it
        var text = Yaml.Lines("# aaa bbb ccc ddd", "#", "# eee");

        // Act: wrap line 1
        var wrapped = Wrap(text, 1, 10);

        // Assert: the overflow stays above the bare number sign
        Assert.Equal(Yaml.Lines("# aaa bbb", "# ccc ddd", "#", "# eee"), wrapped);
    }

    /// <summary>
    ///     Validates that a following line that is indented further than the prefix, or that has another prefix,
    ///     is not part of the paragraph.
    /// </summary>
    [Theory]
    [InlineData("# aaa bbb ccc ddd\n#  indented\n", "# aaa bbb\n# ccc ddd\n#  indented\n")]
    [InlineData("# aaa bbb ccc ddd\n## other\n", "# aaa bbb\n# ccc ddd\n## other\n")]
    [InlineData("# aaa bbb ccc ddd\n#other\n", "# aaa bbb\n# ccc ddd\n#other\n")]
    [InlineData("  # aaa bbb ccc ddd\n# eee\n", "  # aaa\n  # bbb\n  # ccc\n  # ddd\n# eee\n")]
    [InlineData("# aaa bbb ccc ddd\n  # eee\n", "# aaa bbb\n# ccc ddd\n  # eee\n")]
    public void CommentWrapper_Plan_NextLineWithOtherPrefix_IsNotPartOfTheParagraph(string text, string expected)
    {
        // Arrange: a long comment followed by a comment with another indentation, hash count, or no space

        // Act: wrap line 1
        var wrapped = Wrap(text, 1, 10);

        // Assert: only the first line was re-wrapped
        Assert.Equal(expected, wrapped);
    }

    /// <summary>
    ///     Validates that a following line that is a list item, a URL, or a directive does not take overflow.
    /// </summary>
    [Theory]
    [InlineData("# - item")]
    [InlineData("# see https://example.com now")]
    [InlineData("# yamllint disable-line rule:line-length")]
    [InlineData("# key: value")]
    [InlineData("# [a, b]")]
    [InlineData("# {a: 1}")]
    public void CommentWrapper_Plan_NextLineNotProse_IsNotPartOfTheParagraph(string next)
    {
        // Arrange: a long comment followed by a comment line that is not prose
        var text = Yaml.Lines("# aaa bbb ccc ddd", next);

        // Act: wrap line 1
        var wrapped = Wrap(text, 1, 10);

        // Assert: the next line is unchanged
        Assert.Equal(Yaml.Lines("# aaa bbb", "# ccc ddd", next), wrapped);
    }

    /// <summary>
    ///     Validates that a blank line and a line of content end the paragraph.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("key: 1")]
    [InlineData("key: 1 # eee")]
    public void CommentWrapper_Plan_NextLineNotAComment_EndsTheParagraph(string next)
    {
        // Arrange: a long comment followed by an empty line, content, or content with an inline comment, and
        // by a comment that starts a paragraph of its own
        var text = Yaml.Lines("# aaa bbb ccc ddd", next, "# eee");

        // Act: wrap line 1
        var wrapped = Wrap(text, 1, 10);

        // Assert: the overflow is a new line before the following line, and the last comment is untouched
        Assert.Equal(Yaml.Lines("# aaa bbb", "# ccc ddd", next, "# eee"), wrapped);
    }

    /// <summary>
    ///     Validates that list items are left alone.
    /// </summary>
    [Theory]
    [InlineData("# - aaa bbb ccc ddd eee")]
    [InlineData("# * aaa bbb ccc ddd eee")]
    [InlineData("# + aaa bbb ccc ddd eee")]
    [InlineData("# 1. aaa bbb ccc ddd eee")]
    [InlineData("# 12) aaa bbb ccc ddd eee")]
    [InlineData("# - ")]
    public void CommentWrapper_Plan_ListItem_IsLeftAlone(string line)
    {
        // Arrange: a comment that is a list item in the style of Markdown or YAML
        var text = Yaml.Lines(line, "key: 1");

        // Act: plan the edit
        var edit = Plan(text, 1, 10);

        // Assert: nothing to do
        Assert.Null(edit);
    }

    /// <summary>
    ///     Validates that text that only looks like a list item is wrapped like prose.
    /// </summary>
    [Theory]
    [InlineData("# -aaa bbb ccc ddd eee", "# -aaa bbb\n# ccc ddd\n# eee\nkey: 1\n")]
    [InlineData("# 1.aaa bbb ccc ddd eee", "# 1.aaa bbb\n# ccc ddd\n# eee\nkey: 1\n")]
    [InlineData("# a- aaa bbb ccc ddd eee", "# a- aaa bbb\n# ccc ddd\n# eee\nkey: 1\n")]
    public void CommentWrapper_Plan_NotReallyAListItem_IsWrapped(string line, string expected)
    {
        // Arrange: a comment that starts like a list item without being one
        var text = Yaml.Lines(line, "key: 1");

        // Act: wrap the line
        var wrapped = Wrap(text, 1, 12);

        // Assert: wrapped as prose
        Assert.Equal(expected, wrapped);
    }

    /// <summary>
    ///     Validates that comments with a URL are left alone.
    /// </summary>
    [Theory]
    [InlineData("# see https://example.com/a/b/c/d for the details")]
    [InlineData("# aaa bbb ccc ddd ftp://host/x")]
    public void CommentWrapper_Plan_UrlInComment_IsLeftAlone(string line)
    {
        // Arrange: a long comment with a URL
        var text = Yaml.Lines(line, "key: 1");

        // Act: plan the edit
        var edit = Plan(text, 1, 12);

        // Assert: nothing to do
        Assert.Null(edit);
    }

    /// <summary>
    ///     Validates that yamllint directives are left alone, however long they are.
    /// </summary>
    [Theory]
    [InlineData("# yamllint disable-line rule:line-length rule:comments")]
    [InlineData("# yamllint disable")]
    [InlineData("# yamllint")]
    [InlineData("#yamllint disable-line rule:line-length")]
    public void CommentWrapper_Plan_Directive_IsLeftAlone(string line)
    {
        // Arrange: a directive comment
        var text = Yaml.Lines(line, "key: 1");

        // Act: plan the edit with a limit of eleven
        var edit = Plan(text, 1, 11);

        // Assert: nothing to do
        Assert.Null(edit);
    }

    /// <summary>
    ///     Validates that commented-out YAML is left alone: a key with a single word, with a quoted value, with a
    ///     flow collection, or without a value, and a flow collection.
    /// </summary>
    [Theory]
    [InlineData("# some_key: singleword")]
    [InlineData("# some_key: 'quoted value here'")]
    [InlineData("# some_key: \"quoted value here\"")]
    [InlineData("# some_key: [a, b, c, d]")]
    [InlineData("# some_key: {a: 1, b: 2}")]
    [InlineData("# some_key:")]
    [InlineData("# some.key/path-1: singleword")]
    [InlineData("# [alpha, beta, gamma, delta]")]
    [InlineData("# {alpha: 1, beta: 2, gamma: 3}")]
    public void CommentWrapper_Plan_CommentedOutYaml_IsLeftAlone(string line)
    {
        // Arrange: a comment that looks like YAML that was commented out
        var text = Yaml.Lines(line, "key: 1");

        // Act: plan the edit with a limit of nine
        var edit = Plan(text, 1, 9);

        // Assert: nothing to do
        Assert.Null(edit);
    }

    /// <summary>
    ///     Validates that a sentence that starts with a word and a colon is prose.
    /// </summary>
    [Fact]
    public void CommentWrapper_Plan_NoteWithColonAndSeveralWords_IsWrapped()
    {
        // Arrange: a comment that starts with a label, followed by several words
        var text = Yaml.Lines("# Note: this is a long sentence", "key: 1");

        // Act: wrap it
        var wrapped = Wrap(text, 1, 16);

        // Assert: wrapped like prose
        Assert.Equal(Yaml.Lines("# Note: this is", "# a long", "# sentence", "key: 1"), wrapped);
    }

    /// <summary>
    ///     Validates that a shebang and a comment without a space after the number signs are left alone.
    /// </summary>
    [Theory]
    [InlineData("#!/usr/bin/env some long interpreter line", 1)]
    [InlineData("#!/usr/bin/env some long interpreter line", 3)]
    [InlineData("#aaa bbb ccc ddd eee fff", 1)]
    [InlineData("##aaa bbb ccc ddd eee fff", 1)]
    [InlineData("#", 1)]
    public void CommentWrapper_Plan_ShebangOrNoSpaceAfterNumberSign_IsLeftAlone(string line, int position)
    {
        // Arrange: a document with the comment on line one or on line three
        string[] lines = position == 1 ? [line, "key: 1", "x: 2"] : ["# first", "key: 1", line];
        var text = Yaml.Lines(lines);

        // Act: plan the edit for the comment line
        var edit = Plan(text, position, 10);

        // Assert: nothing to do
        Assert.Null(edit);
    }

    /// <summary>
    ///     Validates that a comment that is only a prefix and no words is left alone.
    /// </summary>
    [Fact]
    public void CommentWrapper_Plan_PrefixWithoutWords_IsLeftAlone()
    {
        // Arrange: a number sign and a space, and nothing else
        var text = Yaml.Lines("# ", "key: 1");

        // Act: plan the edit
        var edit = Plan(text, 1, 1);

        // Assert: nothing to do
        Assert.Null(edit);
    }

    /// <summary>
    ///     Validates that the number signs of the prefix are kept and counted in the width.
    /// </summary>
    [Theory]
    [InlineData("## aaa bbb ccc ddd", "## aaa bbb\n## ccc ddd\n")]
    [InlineData("### aaa bbb ccc ddd", "### aaa bbb\n### ccc ddd\n")]
    [InlineData("#  aaa bbb ccc ddd", "#  aaa bbb\n#  ccc ddd\n")]
    public void CommentWrapper_Plan_SeveralNumberSigns_AreKeptInTheNewLines(string line, string expected)
    {
        // Arrange: a comment with two or three number signs, or two spaces after the sign
        var text = Yaml.Lines(line);

        // Act: wrap it
        var wrapped = Wrap(text, 1, 11);

        // Assert: the whole prefix is repeated
        Assert.Equal(expected, wrapped);
    }

    /// <summary>
    ///     Validates that the indentation of the comment is kept, whether it is made of spaces or of a tab.
    /// </summary>
    [Theory]
    [InlineData("    # aaa bbb ccc ddd", "    # aaa bbb\n    # ccc ddd\n", 14)]
    [InlineData("\t# aaa bbb ccc ddd", "\t# aaa bbb\n\t# ccc ddd\n", 11)]
    [InlineData("  # aaa bbb ccc ddd", "  # aaa bbb\n  # ccc ddd\n", 12)]
    public void CommentWrapper_Plan_IndentedComment_KeepsTheIndentation(string line, string expected, int max)
    {
        // Arrange: an indented comment

        // Act: wrap it
        var wrapped = Wrap(Yaml.Lines(line), 1, max);

        // Assert: every new line has the same indentation and prefix
        Assert.Equal(expected, wrapped);
    }

    /// <summary>
    ///     Validates that a word that is longer than the limit is kept whole on a line of its own.
    /// </summary>
    [Theory]
    [InlineData("# aaaaaaaaaaaaaaaaaaaa bb cc", "# aaaaaaaaaaaaaaaaaaaa\n# bb cc\n")]
    [InlineData("# bb aaaaaaaaaaaaaaaaaaaa cc", "# bb\n# aaaaaaaaaaaaaaaaaaaa\n# cc\n")]
    [InlineData("# bb cc aaaaaaaaaaaaaaaaaaaa", "# bb cc\n# aaaaaaaaaaaaaaaaaaaa\n")]
    public void CommentWrapper_Plan_WordLongerThanLimit_IsKeptWhole(string line, string expected)
    {
        // Arrange: a comment with a very long word

        // Act: wrap it with a limit of ten
        var wrapped = Wrap(Yaml.Lines(line), 1, 10);

        // Assert: the word is not cut
        Assert.Equal(expected, wrapped);
    }

    /// <summary>
    ///     Validates that a comment that is only a long word has nothing to wrap.
    /// </summary>
    [Fact]
    public void CommentWrapper_Plan_OnlyOneLongWord_ReturnsNull()
    {
        // Arrange: one word that is longer than the limit
        var text = Yaml.Lines("# aaaaaaaaaaaaaaaaaaaaaaaaaaaaaa");

        // Act: plan the edit
        var edit = Plan(text, 1, 10);

        // Assert: nothing to do
        Assert.Null(edit);
    }

    /// <summary>
    ///     Validates that the new lines are separated by the line terminator of the document, and that the
    ///     terminators of the original lines stay.
    /// </summary>
    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void CommentWrapper_Plan_NewLine_IsWrittenBetweenTheNewLines(string newLine)
    {
        // Arrange: a document with the terminator under test
        var text = "# aaa bbb ccc ddd" + newLine + "# eee" + newLine + "key: 1" + newLine;

        // Act: wrap line 1 with the same terminator
        var wrapped = Wrap(text, 1, 10, newLine);

        // Assert: all lines end with the terminator, and none has a different one
        Assert.Equal("# aaa bbb" + newLine + "# ccc ddd" + newLine + "# eee" + newLine + "key: 1" + newLine, wrapped);
    }

    /// <summary>
    ///     Validates that a comment without a final terminator at the end of the text is wrapped.
    /// </summary>
    [Fact]
    public void CommentWrapper_Plan_LastLineWithoutTerminator_IsWrapped()
    {
        // Arrange: a long comment that is the last line, with no terminator
        var text = "key: 1\n# aaa bbb ccc ddd";

        // Act: wrap line 2
        var wrapped = Wrap(text, 2, 10);

        // Assert: wrapped, and still no terminator at the end
        Assert.Equal("key: 1\n# aaa bbb\n# ccc ddd", wrapped);
    }

    /// <summary>
    ///     Validates that runs of spaces and tabs between words become single spaces, also when the line fits.
    /// </summary>
    [Theory]
    [InlineData("# aaa    bbb   ccc", "# aaa bbb ccc\n")]
    [InlineData("# aaa\tbbb", "# aaa bbb\n")]
    [InlineData("# aaa bbb   ", "# aaa bbb\n")]
    public void CommentWrapper_Plan_RunsOfBlanks_CollapseToOneSpace(string line, string expected)
    {
        // Arrange: a comment with runs of blanks, with a limit that it fits

        // Act: wrap it
        var wrapped = Wrap(Yaml.Lines(line), 1, 80);

        // Assert: single spaces
        Assert.Equal(expected, wrapped);
    }

    /// <summary>
    ///     Validates that the widths are counted in code points.
    /// </summary>
    [Theory]
    [InlineData(9, false)]
    [InlineData(8, true)]
    public void CommentWrapper_Plan_SurrogatePairs_AreCountedOnce(int max, bool wrapped)
    {
        // Arrange: a comment of two words of three characters outside the basic plane; nine code points long
        var text = Yaml.Lines("# \U0001F600\U0001F600\U0001F600 \U0001F600\U0001F600\U0001F600");

        // Act: plan the edit
        var edit = Plan(text, 1, max);

        // Assert: it fits a limit of nine and is wrapped at eight
        Assert.Equal(wrapped, edit is not null);
    }

    /// <summary>
    ///     Validates that the paragraph of a long comment flows over many lines.
    /// </summary>
    [Fact]
    public void CommentWrapper_Plan_ParagraphOfManyLines_IsFilledAgain()
    {
        // Arrange: three comment lines of which the first is too long
        var text = Yaml.Lines("# a1 a2 a3 a4 a5 a6", "# b1 b2", "# c1 c2 c3", "key: 1");

        // Act: wrap line 1 with a limit of twelve
        var wrapped = Wrap(text, 1, 12);

        // Assert: the words fill the lines up to the limit
        Assert.Equal(Yaml.Lines("# a1 a2 a3", "# a4 a5 a6", "# b1 b2 c1", "# c2 c3", "key: 1"), wrapped);
    }

    /// <summary>
    ///     Validates that a comment at the end of a block scalar section or between content keeps its place, so
    ///     that the edit covers the lines of the comment only.
    /// </summary>
    [Fact]
    public void CommentWrapper_Plan_CommentBetweenContent_EditCoversOnlyTheCommentLines()
    {
        // Arrange: content, a long comment, content
        var text = Yaml.Lines("a: 1", "# aaa bbb ccc ddd", "b: 2");

        // Act: plan the edit for line 2
        var edit = Plan(text, 2, 10);

        // Assert: the edit starts at the start of line 2 and ends before its terminator
        Assert.NotNull(edit);
        Assert.Equal(5, edit.Value.Start);
        Assert.Equal(17, edit.Value.Length);
    }

    /// <summary>
    ///     Validates that null arguments are rejected.
    /// </summary>
    [Fact]
    public void CommentWrapper_Plan_NullArguments_ThrowArgumentNullException()
    {
        // Arrange: a document, its comments, and a line
        var document = SourceDocument.Create("# a\n");
        var own = new Dictionary<int, SourceComment>();
        var line = document.Lines[0];

        // Act and assert: each null argument is named
        Assert.Multiple(
            () => Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => CommentWrapper.Plan(null!, own, line, 10, "\n")).ParamName),
            () => Assert.Equal("ownLineComments", Assert.Throws<ArgumentNullException>(() => CommentWrapper.Plan(document, null!, line, 10, "\n")).ParamName),
            () => Assert.Equal("line", Assert.Throws<ArgumentNullException>(() => CommentWrapper.Plan(document, own, null!, 10, "\n")).ParamName),
            () => Assert.Equal("newLine", Assert.Throws<ArgumentNullException>(() => CommentWrapper.Plan(document, own, line, 10, null!)).ParamName));
    }
}
