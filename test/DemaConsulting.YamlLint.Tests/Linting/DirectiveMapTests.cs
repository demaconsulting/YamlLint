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

using DemaConsulting.YamlLint.Linting;
using DemaConsulting.YamlLint.Rules;
using DemaConsulting.YamlLint.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tests.Linting;

/// <summary>
///     Unit tests for <see cref="DirectiveMap"/>.
/// </summary>
public class DirectiveMapTests
{
    /// <summary>
    ///     Creates the directive map of a text.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The map.</returns>
    private static DirectiveMap Map(string text) => DirectiveMap.Create(SourceDocument.Create(text));

    /// <summary>
    ///     Lists the lines of a range on which a rule is disabled.
    /// </summary>
    /// <param name="map">The map.</param>
    /// <param name="ruleId">The rule name.</param>
    /// <param name="lastLine">The last line to look at; the first is 1.</param>
    /// <returns>The disabled lines in order.</returns>
    private static int[] DisabledLines(DirectiveMap map, string ruleId, int lastLine) =>
        [.. Enumerable.Range(1, lastLine).Where(line => map.IsDisabled(ruleId, line))];

    /// <summary>
    ///     Validates that a document without a directive suppresses nothing.
    /// </summary>
    [Fact]
    public void DirectiveMap_Create_NoDirectives_DisablesNothing()
    {
        // Arrange: a document with an ordinary comment
        var text = Yaml.Lines("# a plain comment", "a: 1");

        // Act: create the map
        var map = Map(text);

        // Assert: no rule is disabled on any line and the file is not disabled
        Assert.Multiple(
            () => Assert.False(map.FileDisabled),
            () => Assert.Empty(DisabledLines(map, "line-length", 5)));
    }

    /// <summary>
    ///     Validates that disable without a rule list disables every rule from its own line on.
    /// </summary>
    [Fact]
    public void DirectiveMap_IsDisabled_DisableWithoutRules_DisablesAllRulesFromItsLine()
    {
        // Arrange: a disable comment on line 2
        var map = Map(Yaml.Lines("a: 1", "# yamllint disable", "b: 2", "c: 3"));

        // Act and assert: every rule is disabled from line 2 on, none before
        Assert.Multiple(
            () => Assert.Equal([2, 3, 4, 5], DisabledLines(map, "line-length", 5)),
            () => Assert.Equal([2, 3, 4, 5], DisabledLines(map, "trailing-spaces", 5)),
            () => Assert.False(map.IsDisabled("syntax", 3)));
    }

    /// <summary>
    ///     Validates that disable with a rule list disables only the listed rules.
    /// </summary>
    [Fact]
    public void DirectiveMap_IsDisabled_DisableWithRules_DisablesOnlyListedRules()
    {
        // Arrange: a disable comment that lists two rules
        var map = Map(Yaml.Lines("# yamllint disable rule:line-length rule:trailing-spaces", "a: 1"));

        // Act and assert: the two rules are disabled, another rule is not
        Assert.Multiple(
            () => Assert.True(map.IsDisabled("line-length", 2)),
            () => Assert.True(map.IsDisabled("trailing-spaces", 2)),
            () => Assert.False(map.IsDisabled("empty-lines", 2)));
    }

    /// <summary>
    ///     Validates that enable takes effect on its own line and ends the range.
    /// </summary>
    [Fact]
    public void DirectiveMap_IsDisabled_EnableAfterDisable_EndsRangeOnItsOwnLine()
    {
        // Arrange: disable on line 1 and enable on line 3
        var map = Map(Yaml.Lines("# yamllint disable", "a: 1", "# yamllint enable", "b: 2"));

        // Act and assert: lines 1 and 2 are disabled, line 3 (the enable comment) and 4 are not
        Assert.Equal([1, 2], DisabledLines(map, "line-length", 4));
    }

    /// <summary>
    ///     Validates that enable with a rule list re-enables only those rules.
    /// </summary>
    [Fact]
    public void DirectiveMap_IsDisabled_EnableWithRules_ReEnablesOnlyListedRules()
    {
        // Arrange: everything disabled, then one rule enabled
        var map = Map(Yaml.Lines("# yamllint disable", "a: 1", "# yamllint enable rule:line-length", "b: 2"));

        // Act and assert: line-length is enabled again on line 3 and 4, another rule stays disabled
        Assert.Multiple(
            () => Assert.Equal([1, 2], DisabledLines(map, "line-length", 4)),
            () => Assert.Equal([1, 2, 3, 4], DisabledLines(map, "trailing-spaces", 4)));
    }

    /// <summary>
    ///     Validates that a later disable adds to the rules that are already disabled.
    /// </summary>
    [Fact]
    public void DirectiveMap_IsDisabled_SeveralDisables_AddUp()
    {
        // Arrange: two disable comments that list different rules
        var map = Map(Yaml.Lines(
            "# yamllint disable rule:line-length",
            "a: 1",
            "# yamllint disable rule:trailing-spaces",
            "b: 2"));

        // Act and assert: line-length is disabled from line 1, trailing-spaces from line 3
        Assert.Multiple(
            () => Assert.Equal([1, 2, 3, 4], DisabledLines(map, "line-length", 4)),
            () => Assert.Equal([3, 4], DisabledLines(map, "trailing-spaces", 4)));
    }

    /// <summary>
    ///     Validates that a trailing disable comment also applies from its own line on.
    /// </summary>
    [Fact]
    public void DirectiveMap_IsDisabled_TrailingDisable_AppliesFromItsLine()
    {
        // Arrange: a disable comment that trails content
        var map = Map(Yaml.Lines("a: 1", "b: 2  # yamllint disable rule:line-length", "c: 3"));

        // Act and assert: line-length is disabled from line 2
        Assert.Equal([2, 3, 4], DisabledLines(map, "line-length", 4));
    }

    /// <summary>
    ///     Validates that disable-line in a trailing comment applies to its own line only.
    /// </summary>
    [Fact]
    public void DirectiveMap_IsDisabled_TrailingDisableLine_AppliesToItsOwnLine()
    {
        // Arrange: a disable-line comment that trails content
        var map = Map(Yaml.Lines("a: 1", "b: 2  # yamllint disable-line", "c: 3"));

        // Act and assert: every rule is disabled on line 2 only
        Assert.Multiple(
            () => Assert.Equal([2], DisabledLines(map, "line-length", 4)),
            () => Assert.Equal([2], DisabledLines(map, "empty-lines", 4)));
    }

    /// <summary>
    ///     Validates that disable-line on a line of its own applies to the next line.
    /// </summary>
    [Theory]
    [InlineData("# yamllint disable-line")]
    [InlineData("  # yamllint disable-line")]
    public void DirectiveMap_IsDisabled_OwnLineDisableLine_AppliesToNextLine(string comment)
    {
        // Arrange: a disable-line comment on a line of its own, possibly indented
        var map = Map(Yaml.Lines("a:", comment, "  b: 2", "  c: 3"));

        // Act and assert: every rule is disabled on line 3 only
        Assert.Equal([3], DisabledLines(map, "line-length", 4));
    }

    /// <summary>
    ///     Validates that disable-line with a rule list disables only the listed rules.
    /// </summary>
    [Fact]
    public void DirectiveMap_IsDisabled_DisableLineWithRules_DisablesOnlyListedRules()
    {
        // Arrange: a disable-line comment that lists one rule
        var map = Map(Yaml.Lines("a: 1  # yamllint disable-line rule:line-length"));

        // Act and assert: the rule is disabled on the line, another rule is not
        Assert.Multiple(
            () => Assert.True(map.IsDisabled("line-length", 1)),
            () => Assert.False(map.IsDisabled("trailing-spaces", 1)));
    }

    /// <summary>
    ///     Validates that disable-file on the first line disables the file, with the spacing that yamllint accepts.
    /// </summary>
    [Theory]
    [InlineData("# yamllint disable-file")]
    [InlineData("#yamllint disable-file")]
    [InlineData("#   yamllint disable-file   ")]
    public void DirectiveMap_FileDisabled_DisableFileOnFirstLine_IsTrue(string firstLine)
    {
        // Arrange: a document whose first line is the disable-file comment
        var map = Map(Yaml.Lines(firstLine, "a: 1"));

        // Act and assert: the file is disabled
        Assert.True(map.FileDisabled);
    }

    /// <summary>
    ///     Validates that disable-file anywhere but the whole first line, or with other spacing, has no effect.
    /// </summary>
    [Theory]
    [InlineData("a: 1\n# yamllint disable-file\n")]
    [InlineData("a: 1  # yamllint disable-file\n")]
    [InlineData("  # yamllint disable-file\n")]
    [InlineData("# yamllint  disable-file\n")]
    [InlineData("# yamllint disable-file rule:line-length\n")]
    public void DirectiveMap_FileDisabled_DisableFileNotOnFirstLine_IsFalse(string text)
    {
        // Arrange: a disable-file comment that is not the whole first line
        var map = Map(text);

        // Act and assert: the file is not disabled and no rule is disabled
        Assert.Multiple(
            () => Assert.False(map.FileDisabled),
            () => Assert.False(map.IsDisabled("line-length", 1)),
            () => Assert.False(map.IsDisabled("line-length", 2)));
    }

    /// <summary>
    ///     Validates that a name that is not a rule has no effect on the rules.
    /// </summary>
    [Fact]
    public void DirectiveMap_IsDisabled_UnknownRuleId_DoesNotDisableKnownRules()
    {
        // Arrange: a disable comment that lists a name that is not a rule
        var map = Map(Yaml.Lines("# yamllint disable rule:no-such-rule", "a: 1"));

        // Act and assert: no known rule is disabled
        Assert.All(RuleCatalog.RuleIds, id => Assert.False(map.IsDisabled(id, 2)));
    }

    /// <summary>
    ///     Validates that comments that only look like directives are not directives.
    /// </summary>
    [Theory]
    [InlineData("# yamllint-disable")]
    [InlineData("#yamllint disable")]
    [InlineData("# yamllint disable foo")]
    [InlineData("# yamllint disable-lines")]
    [InlineData("# yamllint disabled")]
    [InlineData("# yamllint disable rule:")]
    [InlineData("# YAMLLINT disable")]
    [InlineData("# yamllint disable # why")]
    [InlineData("# note: yamllint disable")]
    [InlineData("#  yamllint disable")]
    [InlineData("#\tyamllint disable")]
    [InlineData("# yamllint  disable")]
    [InlineData("# yamllint disable  rule:line-length")]
    [InlineData("# yamllint disable rule:line-length  rule:empty-lines")]
    [InlineData("# yamllint disable-line  rule:line-length")]
    public void DirectiveMap_IsDisabled_NearMissComment_IsNotADirective(string comment)
    {
        // Arrange: a comment that resembles a directive
        var map = Map(Yaml.Lines(comment, "a: 1"));

        // Act and assert: nothing is disabled
        Assert.Multiple(
            () => Assert.False(map.FileDisabled),
            () => Assert.Empty(DisabledLines(map, "line-length", 3)));
    }

    /// <summary>
    ///     Validates that text that looks like a directive inside scalars is not a directive.
    /// </summary>
    [Fact]
    public void DirectiveMap_IsDisabled_HashInsideScalars_IsNotADirective()
    {
        // Arrange: directive-like text in a quoted scalar, a block scalar, and a plain scalar
        var map = Map(Yaml.Lines(
            "a: \"# yamllint disable\"",
            "b: |",
            "  # yamllint disable",
            "c: x # not a directive",
            "d: url#yamllint disable"));

        // Act and assert: nothing is disabled
        Assert.Empty(DisabledLines(map, "line-length", 6));
    }

    /// <summary>
    ///     Validates that comments before a scanner failure still count.
    /// </summary>
    [Fact]
    public void DirectiveMap_IsDisabled_ScannerFailureAfterDirective_KeepsEarlierDirectives()
    {
        // Arrange: a directive followed by text that makes the scanner fail
        var map = Map(Yaml.Lines("# yamllint disable rule:line-length", "a: [1, 2", "b: c"));

        // Act and assert: the directive before the failure is honored
        Assert.Equal([1, 2, 3, 4], DisabledLines(map, "line-length", 4));
    }

    /// <summary>
    ///     Validates that a document on which the scanner reports error tokens still gives its earlier
    ///     directives, and that reading it ends.
    /// </summary>
    [Fact]
    public void DirectiveMap_Create_ScannerErrorTokens_EndsAndKeepsEarlierDirectives()
    {
        // Arrange: a directive followed by a multi-line plain scalar that is followed by a mapping key,
        // which makes the scanner report error tokens without ever reaching the end of the text
        var map = Map(Yaml.Lines("# yamllint disable rule:line-length", "word", "key: value", "# yamllint enable"));

        // Act and assert: the directive before the failure is honored and creating the map returned
        Assert.True(map.IsDisabled("line-length", 3));
    }

    /// <summary>
    ///     Validates that directives are found in a document with carriage return line endings.
    /// </summary>
    [Fact]
    public void DirectiveMap_IsDisabled_CrlfDocument_FindsDirectives()
    {
        // Arrange: a document with carriage return and line feed endings
        var map = Map(Yaml.LinesCrlf("a: 1", "# yamllint disable-line", "b: 2"));

        // Act and assert: the next line is disabled
        Assert.Equal([3], DisabledLines(map, "line-length", 4));
    }

    /// <summary>
    ///     Validates that directives are found, with the same effect, in documents that end their lines with
    ///     line feed and with carriage return and line feed.
    /// </summary>
    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void DirectiveMap_IsDisabled_SupportedLineEndings_GiveSameDisabledLines(string ending)
    {
        // Arrange: a range for one rule and a line of its own that disables the next line
        var text = string.Concat(
            new[] { "a: 1", "# yamllint disable rule:line-length", "b: 2", "# yamllint enable", "# yamllint disable-line", "c: 3", "d: 4" }
                .Select(line => line + ending));

        // Act: create the map
        var map = Map(text);

        // Assert: line-length is disabled from the range comment up to the enable comment, and on line 6
        Assert.Equal([2, 3, 6], DisabledLines(map, "line-length", 7));
    }

    /// <summary>
    ///     Validates that a lone carriage return is not a line ending, so that a directive after it is not
    ///     recognized.
    /// </summary>
    [Fact]
    public void DirectiveMap_IsDisabled_LoneCarriageReturn_IsNotALineEnding()
    {
        // Arrange: a document in which the line is ended by a carriage return only
        var map = Map("a: 1\r# yamllint disable\rb: 2\n");

        // Act and assert: the comment is not on a line of its own, and nothing is disabled
        Assert.Multiple(
            () => Assert.False(map.FileDisabled),
            () => Assert.Empty(DisabledLines(map, "line-length", 4)));
    }

    /// <summary>
    ///     Validates that a directive on the last line without a terminator is found.
    /// </summary>
    [Fact]
    public void DirectiveMap_IsDisabled_DirectiveOnLastLineWithoutTerminator_IsFound()
    {
        // Arrange: a trailing disable-line comment with no final line feed
        var map = Map(Yaml.LinesWithoutFinalNewline("a: 1", "b: 2  # yamllint disable-line"));

        // Act and assert: line 2 is disabled
        Assert.Equal([2], DisabledLines(map, "line-length", 3));
    }

    /// <summary>
    ///     Validates that the empty text has no directives.
    /// </summary>
    [Fact]
    public void DirectiveMap_Create_EmptyText_DisablesNothing()
    {
        // Arrange: the empty text

        // Act: create the map
        var map = Map(string.Empty);

        // Assert: nothing is disabled
        Assert.Multiple(
            () => Assert.False(map.FileDisabled),
            () => Assert.False(map.IsDisabled("line-length", 1)));
    }

    /// <summary>
    ///     Validates that a null document is rejected.
    /// </summary>
    [Fact]
    public void DirectiveMap_Create_NullDocument_ThrowsArgumentNullException()
    {
        // Arrange: no setup required

        // Act and assert: a null document is rejected
        Assert.Throws<ArgumentNullException>(() => DirectiveMap.Create(null!));
    }
}
