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

namespace DemaConsulting.YamlLint.Tests.Fixing;

/// <summary>
///     Unit tests for <see cref="DataSnapshot"/>, including the YAML 1.1 resolution of plain scalars that it
///     uses.
/// </summary>
public class DataSnapshotTests
{
    /// <summary>
    ///     Reads a text that must be well-formed.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The snapshot.</returns>
    private static DataSnapshot Read(string text)
    {
        var snapshot = DataSnapshot.TryRead(text);
        Assert.NotNull(snapshot);
        return snapshot;
    }

    /// <summary>
    ///     Determines whether two texts describe the same data, checking that the answer does not depend on the order.
    /// </summary>
    /// <param name="first">The first text.</param>
    /// <param name="second">The second text.</param>
    /// <param name="relaxation">The allowed differences.</param>
    /// <returns><see langword="true"/> when the data is equivalent.</returns>
    private static bool Equivalent(string first, string second, DataRelaxation relaxation = DataRelaxation.None)
    {
        var forward = Read(first).IsEquivalentTo(Read(second), relaxation);
        var backward = Read(second).IsEquivalentTo(Read(first), relaxation);
        Assert.Equal(forward, backward);
        return forward;
    }

    /// <summary>
    ///     Validates that a text is equivalent to itself.
    /// </summary>
    [Fact]
    public void DataSnapshot_IsEquivalentTo_SameText_ReturnsTrue()
    {
        // Arrange: a text with a mapping, a sequence, an anchor, and an alias
        const string text = "a: 1\nb: [x, y]\nc: &z {k: v}\nd: *z\n";

        // Act and assert: it is equivalent to itself
        Assert.True(Equivalent(text, text));
    }

    /// <summary>
    ///     Validates that what a loader does not see does not matter: comments, spacing, styles, and markers.
    /// </summary>
    /// <param name="first">The first text.</param>
    /// <param name="second">The second text.</param>
    [Theory]
    [InlineData("a: 1 # comment\n# other\nb: 2\n", "a: 1\nb: 2\n")]
    [InlineData("a:    1\nb:\t2\n", "a: 1\nb: 2\n")]
    [InlineData("a:\n  b: 1\n  c: 2\n", "a: {b: 1, c: 2}\n")]
    [InlineData("a:\n  - 1\n  - 2\n", "a: [1, 2]\n")]
    [InlineData("- 1\n- 2\n", "[1, 2]\n")]
    [InlineData("a: 'x'\n", "a: \"x\"\n")]
    [InlineData("a: x\n", "a: 'x'\n")]
    [InlineData("a: x\n", "a: \"x\"\n")]
    [InlineData("a: 1\n", "---\na: 1\n...\n")]
    [InlineData("a: 1\n", "%YAML 1.1\n---\na: 1\n")]
    [InlineData("? a\n: b\n", "a: b\n")]
    [InlineData("x\n", "'x'\n")]
    [InlineData("a: |\n  x\n", "a: \"x\\n\"\n")]
    [InlineData("a: >\n  x\n  y\n", "a: \"x y\\n\"\n")]
    [InlineData("a: one\n  two\n", "a: one two\n")]
    [InlineData("a: |\r\n  x\r\n  y\r\n", "a: |\n  x\n  y\n")]
    [InlineData("a: 1\r\nb: 2\r\n", "a: 1\nb: 2\n")]
    [InlineData("", "# only a comment\n")]
    [InlineData("", "\n\n")]
    public void DataSnapshot_IsEquivalentTo_DifferenceNotSeenByLoader_ReturnsTrue(string first, string second)
    {
        // Arrange: two texts that a loader reads to the same data

        // Act and assert: they are equivalent
        Assert.True(Equivalent(first, second));
    }

    /// <summary>
    ///     Validates that renaming an anchor together with its aliases keeps the data.
    /// </summary>
    [Fact]
    public void DataSnapshot_IsEquivalentTo_AnchorRenamedWithAliases_ReturnsTrue()
    {
        // Arrange: two texts that differ only in the name of the anchor
        const string first = "a: &x [1]\nb: *x\n";
        const string second = "a: &renamed [1]\nb: *renamed\n";

        // Act and assert: they are equivalent
        Assert.True(Equivalent(first, second));
    }

    /// <summary>
    ///     Validates that renaming the later one of two anchors of the same name, with its aliases, keeps the data.
    /// </summary>
    [Fact]
    public void DataSnapshot_IsEquivalentTo_DuplicateAnchorRenamed_ReturnsTrue()
    {
        // Arrange: a text that defines the anchor x twice and one that renames the second definition
        const string first = "a: &x 1\nb: *x\nc: &x 2\nd: *x\n";
        const string second = "a: &x 1\nb: *x\nc: &y 2\nd: *y\n";

        // Act and assert: each alias refers to the same node in both texts
        Assert.True(Equivalent(first, second));
    }

    /// <summary>
    ///     Validates that an alias that is replaced by an inline copy of its node is a different structure.
    /// </summary>
    [Fact]
    public void DataSnapshot_IsEquivalentTo_AliasReplacedByCopy_ReturnsFalse()
    {
        // Arrange: a text with an alias and one with the copy of the anchored value
        const string alias = "a: &x [1]\nb: *x\n";
        const string copy = "a: [1]\nb: [1]\n";

        // Act and assert: they are different
        Assert.False(Equivalent(alias, copy));
    }

    /// <summary>
    ///     Validates that an alias that refers to another anchor is different.
    /// </summary>
    [Fact]
    public void DataSnapshot_IsEquivalentTo_AliasRetargeted_ReturnsFalse()
    {
        // Arrange: two texts whose last alias refers to anchors with different content
        const string first = "a: &x 1\nb: &y 2\nc: *x\n";
        const string second = "a: &x 1\nb: &y 2\nc: *y\n";

        // Act and assert: they are different
        Assert.False(Equivalent(first, second));
    }

    /// <summary>
    ///     Validates that an alias is compared by what it refers to, so that moving other entries does not change it.
    /// </summary>
    [Fact]
    public void DataSnapshot_IsEquivalentTo_EntriesMovedAroundAnAlias_ReturnsTrueWithKeyOrderRelaxation()
    {
        // Arrange: two texts that differ in the place of an entry before the anchor
        const string first = "z: 0\na: &x [1]\nb: *x\n";
        const string second = "a: &x [1]\nb: *x\nz: 0\n";

        // Act and assert: the alias refers to the same content in both texts
        Assert.True(Equivalent(first, second, DataRelaxation.KeyOrder));
    }

    /// <summary>
    ///     Validates that an alias that would come before its anchor is a different structure.
    /// </summary>
    [Fact]
    public void DataSnapshot_IsEquivalentTo_AliasMovedBeforeItsAnchor_ReturnsFalse()
    {
        // Arrange: two texts that differ in the order of the anchor and the alias
        const string first = "a: &x [1]\nb: *x\n";
        const string second = "b: *x\na: &x [1]\n";

        // Act and assert: the alias of the second text refers to nothing
        Assert.False(Equivalent(first, second, DataRelaxation.KeyOrder));
    }

    /// <summary>
    ///     Validates that a core tag that states what a scalar already is does not change the data.
    /// </summary>
    /// <param name="first">The first text.</param>
    /// <param name="second">The second text.</param>
    [Theory]
    [InlineData("a: !!bool yes\n", "a: true\n")]
    [InlineData("a: !!bool true\n", "a: yes\n")]
    [InlineData("a: !!int 010\n", "a: 8\n")]
    [InlineData("a: !!float 1.5\n", "a: 1.50\n")]
    [InlineData("a: !!null ~\n", "a: null\n")]
    [InlineData("a: !!str text\n", "a: 'text'\n")]
    [InlineData("a: !!str yes\n", "a: 'yes'\n")]
    public void DataSnapshot_IsEquivalentTo_CoreTagThatStatesTheType_ReturnsTrue(string first, string second)
    {
        // Arrange: a scalar with and without the tag that its spelling already implies

        // Act and assert: the YAML 1.1 data is the same
        Assert.True(Equivalent(first, second, DataRelaxation.Yaml12Values));
    }

    /// <summary>
    ///     Validates that a core tag that states the type of a spelling that both schemas resolve alike is the same
    ///     data under both schemas, and that one that only YAML 1.1 resolves is not.
    /// </summary>
    [Fact]
    public void DataSnapshot_IsEquivalentTo_CoreTagUnderBothSchemas_FollowsTheSpelling()
    {
        // Arrange: tags on spellings that are the same type under both schemas, and on one that is not
        // Act and assert: the first are equivalent without a relaxation, the last one is not
        Assert.Multiple(
            () => Assert.True(Equivalent("a: !!bool true\n", "a: True\n")),
            () => Assert.True(Equivalent("a: !!int 10\n", "a: 10\n")),
            () => Assert.True(Equivalent("a: !!str yes\n", "a: 'yes'\n")),
            () => Assert.False(Equivalent("a: !!bool yes\n", "a: true\n")),
            () => Assert.False(Equivalent("a: !!int 010\n", "a: 8\n")));
    }

    /// <summary>
    ///     Validates that a core tag that changes the type of a scalar changes the data.
    /// </summary>
    /// <param name="first">The first text.</param>
    /// <param name="second">The second text.</param>
    [Theory]
    [InlineData("a: !!str yes\n", "a: yes\n")]
    [InlineData("a: !!str 8\n", "a: 8\n")]
    [InlineData("a: !!bool yes\n", "a: 'yes'\n")]
    [InlineData("a: !!int 8\n", "a: !!float 8\n")]
    public void DataSnapshot_IsEquivalentTo_CoreTagThatChangesTheType_ReturnsFalse(string first, string second)
    {
        // Arrange: a scalar whose tag decides another type than its spelling

        // Act and assert: the data differs
        Assert.False(Equivalent(first, second));
    }

    /// <summary>
    ///     Validates that a changed value, key, or structure makes the data different.
    /// </summary>
    /// <param name="first">The first text.</param>
    /// <param name="second">The second text.</param>
    [Theory]
    [InlineData("a: 1\n", "a: 2\n")]
    [InlineData("a: 1\n", "b: 1\n")]
    [InlineData("a: x\n", "a: y\n")]
    [InlineData("a: [1]\n", "a: 1\n")]
    [InlineData("a: [1]\n", "a: {1: 1}\n")]
    [InlineData("a: [1, 2]\n", "a: [2, 1]\n")]
    [InlineData("a: [1, 2]\n", "a: [1, 2, 3]\n")]
    [InlineData("a: 1\n", "a: 1\nb: 2\n")]
    [InlineData("a: x\n", "a: 'x '\n")]
    [InlineData("a: |\n  x\n", "a: |-\n  x\n")]
    [InlineData("a: |\n  x\n", "a: x\n")]
    [InlineData("a: 1\n", "")]
    public void DataSnapshot_IsEquivalentTo_ChangedData_ReturnsFalse(string first, string second)
    {
        // Arrange: two texts that load to different data

        // Act and assert: they are different
        Assert.False(Equivalent(first, second));
    }

    /// <summary>
    ///     Validates that the number of documents is part of the data.
    /// </summary>
    [Fact]
    public void DataSnapshot_IsEquivalentTo_DifferentNumberOfDocuments_ReturnsFalse()
    {
        // Arrange: a stream of two documents and a stream of one
        const string two = "a: 1\n---\nb: 2\n";
        const string one = "a: 1\n";

        // Act and assert: they are different
        Assert.False(Equivalent(two, one));
    }

    /// <summary>
    ///     Validates that the documents are compared one by one.
    /// </summary>
    [Fact]
    public void DataSnapshot_IsEquivalentTo_DocumentsSwapped_ReturnsFalse()
    {
        // Arrange: two streams with the same documents in another order
        const string first = "a: 1\n---\nb: 2\n";
        const string second = "b: 2\n---\na: 1\n";

        // Act and assert: they are different
        Assert.False(Equivalent(first, second));
    }

    /// <summary>
    ///     Validates that an anchor does not reach into the next document.
    /// </summary>
    [Fact]
    public void DataSnapshot_IsEquivalentTo_AnchorsDoNotCrossDocuments_ReturnsTrue()
    {
        // Arrange: two streams that use the same anchor name in two documents, with another name in the second
        const string first = "a: &x 1\nb: *x\n---\nc: &x 2\nd: *x\n";
        const string second = "a: &x 1\nb: *x\n---\nc: &y 2\nd: *y\n";

        // Act and assert: the aliases of each document refer to the anchor of that document
        Assert.True(Equivalent(first, second));
    }

    /// <summary>
    ///     Validates that a plain scalar and a quoted scalar of a type that is not text are different, because the
    ///     loader reads the quoted one as text.
    /// </summary>
    /// <param name="plain">The plain spelling.</param>
    /// <param name="quoted">The quoted spelling.</param>
    [Theory]
    [InlineData("a: 8\n", "a: \"8\"\n")]
    [InlineData("a: 8\n", "a: '8'\n")]
    [InlineData("a: yes\n", "a: \"yes\"\n")]
    [InlineData("a: true\n", "a: 'true'\n")]
    [InlineData("a: ~\n", "a: '~'\n")]
    [InlineData("a: null\n", "a: 'null'\n")]
    [InlineData("a:\n", "a: ''\n")]
    [InlineData("a: 1.5\n", "a: \"1.5\"\n")]
    [InlineData("a: .inf\n", "a: '.inf'\n")]
    [InlineData("a: 2001-12-14\n", "a: '2001-12-14'\n")]
    [InlineData("a: 0x1F\n", "a: '0x1F'\n")]
    [InlineData("a: <<\n", "a: '<<'\n")]
    public void DataSnapshot_IsEquivalentTo_PlainScalarOfOtherTypeVersusQuoted_ReturnsFalse(string plain, string quoted)
    {
        // Arrange: a plain scalar that resolves to a number, boolean, null, or timestamp and its quoted spelling

        // Act and assert: the data differs
        Assert.False(Equivalent(plain, quoted));
    }

    /// <summary>
    ///     Validates that different spellings of one value of YAML 1.1 are equivalent.
    /// </summary>
    /// <param name="first">The first spelling.</param>
    /// <param name="second">The second spelling.</param>
    [Theory]
    [InlineData("yes", "true")]
    [InlineData("Yes", "TRUE")]
    [InlineData("on", "True")]
    [InlineData("no", "false")]
    [InlineData("Off", "FALSE")]
    [InlineData("010", "8")]
    [InlineData("0x1F", "31")]
    [InlineData("0x1f", "0x1F")]
    [InlineData("0b101", "5")]
    [InlineData("1_000", "1000")]
    [InlineData("+12", "12")]
    [InlineData("-0", "0")]
    [InlineData("1:30", "90")]
    [InlineData("1.0", "1.00")]
    [InlineData("1.50", "1.5")]
    [InlineData("1_0.5", "10.5")]
    [InlineData("+1.5", "1.5")]
    [InlineData(".5", "0.5")]
    [InlineData("1.", "1.0")]
    [InlineData("1.5e+3", "1500.0")]
    [InlineData("1:30.5", "90.5")]
    [InlineData(".inf", ".Inf")]
    [InlineData("-.inf", "-.INF")]
    [InlineData(".nan", ".NaN")]
    [InlineData("~", "null")]
    [InlineData("null", "Null")]
    [InlineData("NULL", "~")]
    [InlineData("123456789012345678901234567890", "123_456_789_012_345_678_901_234_567_890")]
    public void DataSnapshot_IsEquivalentTo_SpellingsOfOneValue_ReturnsTrue(string first, string second)
    {
        // Arrange: two spellings that the YAML 1.1 loader resolves to the same value
        var firstText = "a: " + first + "\n";
        var secondText = "a: " + second + "\n";

        // Act and assert: they are equivalent when the YAML 1.1 reading is compared
        Assert.True(Equivalent(firstText, secondText, DataRelaxation.Yaml12Values));
    }

    /// <summary>
    ///     Validates that the empty value and the spellings of null are equivalent.
    /// </summary>
    [Fact]
    public void DataSnapshot_IsEquivalentTo_EmptyValueAndNullSpellings_ReturnsTrue()
    {
        // Arrange: four spellings of null
        var empty = "a:\n";
        var tilde = "a: ~\n";
        var word = "a: null\n";
        var flow = "{a: }\n";

        // Act and assert: all are equivalent
        Assert.Multiple(
            () => Assert.True(Equivalent(empty, tilde)),
            () => Assert.True(Equivalent(empty, word)),
            () => Assert.True(Equivalent(empty, flow)));
    }

    /// <summary>
    ///     Validates that values of different types or different values are different, whatever their spelling.
    /// </summary>
    /// <param name="first">The first spelling.</param>
    /// <param name="second">The second spelling.</param>
    [Theory]
    [InlineData("yes", "no")]
    [InlineData("yes", "y")]
    [InlineData("1", "1.0")]
    [InlineData("1", "true")]
    [InlineData("0", "false")]
    [InlineData("0", "~")]
    [InlineData("010", "10")]
    [InlineData("08", "8")]
    [InlineData("0x1F", "1F")]
    [InlineData("1.5", "1.6")]
    [InlineData(".inf", "-.inf")]
    [InlineData(".inf", ".nan")]
    [InlineData("1:30", "1.30")]
    [InlineData("1e3", "1000")]
    [InlineData("null", "nil")]
    [InlineData("<<", "x")]
    public void DataSnapshot_IsEquivalentTo_DifferentValues_ReturnsFalse(string first, string second)
    {
        // Arrange: two spellings that the YAML 1.1 loader resolves to different values
        var firstText = "a: " + first + "\n";
        var secondText = "a: " + second + "\n";

        // Act and assert: they are different
        Assert.False(Equivalent(firstText, secondText));
    }

    /// <summary>
    ///     Validates that timestamps are compared by their text.
    /// </summary>
    [Fact]
    public void DataSnapshot_IsEquivalentTo_Timestamps_AreComparedByText()
    {
        // Arrange: the same timestamp twice, a different date, and the same moment in another spelling
        const string date = "a: 2001-12-14\n";
        const string sameDate = "a: 2001-12-14 # note\n";
        const string otherDate = "a: 2001-12-15\n";
        const string lower = "a: 2001-12-14t21:59:43\n";
        const string upper = "a: 2001-12-14T21:59:43\n";

        // Act and assert: only the identical text is equivalent
        Assert.Multiple(
            () => Assert.True(Equivalent(date, sameDate)),
            () => Assert.False(Equivalent(date, otherDate)),
            () => Assert.False(Equivalent(lower, upper)));
    }

    /// <summary>
    ///     Validates that tags are part of the data.
    /// </summary>
    /// <param name="first">The first text.</param>
    /// <param name="second">The second text.</param>
    [Theory]
    [InlineData("a: !!str 1\n", "a: 1\n")]
    [InlineData("a: !!str 1\n", "a: !!int 1\n")]
    [InlineData("a: !foo 1\n", "a: !bar 1\n")]
    [InlineData("a: !!str 010\n", "a: !!str 8\n")]
    [InlineData("a: !!seq [1]\n", "a: [1]\n")]
    [InlineData("a: !!map {b: 1}\n", "a: {b: 1}\n")]
    public void DataSnapshot_IsEquivalentTo_TagChanged_ReturnsFalse(string first, string second)
    {
        // Arrange: two texts that differ in a tag or in the tagged value

        // Act and assert: they are different
        Assert.False(Equivalent(first, second));
    }

    /// <summary>
    ///     Validates that the same tag on the same value is equivalent.
    /// </summary>
    [Fact]
    public void DataSnapshot_IsEquivalentTo_SameTag_ReturnsTrue()
    {
        // Arrange: two spellings of one tagged value
        const string first = "a: !!str   1\n";
        const string second = "a: !!str 1 # c\n";

        // Act and assert: they are equivalent
        Assert.True(Equivalent(first, second));
    }

    /// <summary>
    ///     Validates that the order of the keys is data when no relaxation is given.
    /// </summary>
    [Fact]
    public void DataSnapshot_IsEquivalentTo_KeyOrderChangedWithoutRelaxation_ReturnsFalse()
    {
        // Arrange: two mappings with the same entries in another order
        const string first = "a: 1\nb: 2\n";
        const string second = "b: 2\na: 1\n";

        // Act and assert: they are different
        Assert.False(Equivalent(first, second, DataRelaxation.None));
    }

    /// <summary>
    ///     Validates that the key order is ignored with the key order relaxation, also in nested mappings.
    /// </summary>
    [Fact]
    public void DataSnapshot_IsEquivalentTo_KeyOrderChangedWithKeyOrderRelaxation_ReturnsTrue()
    {
        // Arrange: two documents with reordered keys at two levels
        const string first = "a: 1\nb: {x: 1, y: 2}\n";
        const string second = "b: {y: 2, x: 1}\na: 1\n";

        // Act and assert: they are equivalent with the relaxation
        Assert.True(Equivalent(first, second, DataRelaxation.KeyOrder));
    }

    /// <summary>
    ///     Validates that the key order relaxation does not hide changed values or the order of a sequence.
    /// </summary>
    [Fact]
    public void DataSnapshot_IsEquivalentTo_KeyOrderRelaxation_StillComparesValuesAndSequences()
    {
        // Arrange: a reordering that also changes a value, and a reordered sequence
        const string first = "a: 1\nb: 2\n";
        const string changed = "b: 2\na: 3\n";
        const string sequence = "a: [1, 2]\n";
        const string reversed = "a: [2, 1]\n";

        // Act and assert: both are still different
        Assert.Multiple(
            () => Assert.False(Equivalent(first, changed, DataRelaxation.KeyOrder)),
            () => Assert.False(Equivalent(sequence, reversed, DataRelaxation.KeyOrder)));
    }

    /// <summary>
    ///     Validates that a removed duplicate key is a change of the data, with every relaxation, because no fix may
    ///     delete an entry (issue 19).
    /// </summary>
    [Fact]
    public void DataSnapshot_IsEquivalentTo_DuplicateKeyRemoved_ReturnsFalseWithEveryRelaxation()
    {
        // Arrange: a mapping that repeats a key and the mapping that keeps its last value, also nested
        const string duplicated = "a: 1\nb: 2\na: 3\n";
        const string deduplicated = "b: 2\na: 3\n";
        const string nestedDuplicated = "m:\n  a: 1\n  a: 2\n";
        const string nestedDeduplicated = "m:\n  a: 2\n";

        // Act and assert: different, whatever is allowed
        Assert.Multiple(
            () => Assert.False(Equivalent(duplicated, deduplicated, DataRelaxation.None)),
            () => Assert.False(Equivalent(duplicated, deduplicated, DataRelaxation.KeyOrder)),
            () => Assert.False(Equivalent(duplicated, deduplicated, DataRelaxation.Yaml12Values | DataRelaxation.KeyOrder)),
            () => Assert.False(Equivalent(nestedDuplicated, nestedDeduplicated, DataRelaxation.KeyOrder | DataRelaxation.Yaml12Values)));
    }

    /// <summary>
    ///     Validates that a spelling that has one value under YAML 1.1 and another under YAML 1.2 is not the same
    ///     data without the YAML 1.2 relaxation.
    /// </summary>
    [Theory]
    [InlineData("a: yes\n", "a: true\n")]
    [InlineData("a: no\n", "a: false\n")]
    [InlineData("a: 0755\n", "a: 493\n")]
    [InlineData("a: 1_000\n", "a: 1000\n")]
    [InlineData("a: 0b11\n", "a: 3\n")]
    [InlineData("a: 1:30\n", "a: 90\n")]
    public void DataSnapshot_IsEquivalentTo_YamlOneOneValueKeptYamlOneTwoChanged_OnlyWithYaml12ValuesRelaxation(
        string first, string second)
    {
        // Arrange: two spellings that are the same value to yamllint's loader and different to a YAML 1.2 loader

        // Act and assert: not equivalent by default, equivalent when only the YAML 1.1 reading is compared
        Assert.Multiple(
            () => Assert.False(Equivalent(first, second, DataRelaxation.None)),
            () => Assert.True(Equivalent(first, second, DataRelaxation.Yaml12Values)));
    }

    /// <summary>
    ///     Validates that a spelling that has one value under YAML 1.2 and another under YAML 1.1 is not the same data.
    /// </summary>
    [Theory]
    [InlineData("a: '0o10'\n", "a: 0o10\n")]
    [InlineData("a: 'yes'\n", "a: yes\n")]
    [InlineData("a: '010'\n", "a: 010\n")]
    [InlineData("a: '2001-01-01'\n", "a: 2001-01-01\n")]
    public void DataSnapshot_IsEquivalentTo_UnquotingChangesAValueUnderOneSchema_ReturnsFalse(string quoted, string plain)
    {
        // Arrange: a quoted text and its unquoted spelling

        // Act and assert: the unquoted spelling is not text under at least one of the schemas, so the data differs
        Assert.False(Equivalent(quoted, plain, DataRelaxation.None));
    }

    /// <summary>
    ///     Validates that spellings that have the same value under both schemas are equivalent.
    /// </summary>
    [Theory]
    [InlineData("a: 'text'\n", "a: text\n")]
    [InlineData("a:\n", "a: null\n")]
    [InlineData("a: 'true'\n", "a: \"true\"\n")]
    [InlineData("a: 1\n", "a: !!int 1\n")]
    [InlineData("a: &x [1]\nb: *x\n", "a: &y [1]\nb: *y\n")]
    public void DataSnapshot_IsEquivalentTo_SameValueUnderBothSchemas_ReturnsTrue(string first, string second)
    {
        // Arrange: two spellings of the same data

        // Act and assert: equivalent under both schemas, without any relaxation
        Assert.True(Equivalent(first, second, DataRelaxation.None));
    }

    /// <summary>
    ///     Validates that the YAML 1.2 relaxation does not hide a change of the YAML 1.1 value, of the keys, or of the
    ///     structure.
    /// </summary>
    [Fact]
    public void DataSnapshot_IsEquivalentTo_Yaml12ValuesRelaxation_StillComparesTheYamlOneOneData()
    {
        // Arrange: changed values and a reordering
        // Act and assert: still different
        Assert.Multiple(
            () => Assert.False(Equivalent("a: yes\n", "a: false\n", DataRelaxation.Yaml12Values)),
            () => Assert.False(Equivalent("a: 0755\n", "a: 755\n", DataRelaxation.Yaml12Values)),
            () => Assert.False(Equivalent("a: 1\nb: 2\n", "b: 2\na: 1\n", DataRelaxation.Yaml12Values)),
            () => Assert.False(Equivalent("a: 1\n", "a: [1]\n", DataRelaxation.Yaml12Values)));
    }

    /// <summary>
    ///     Validates that an alias keeps its structure under both schemas: the content that it refers to is compared.
    /// </summary>
    [Fact]
    public void DataSnapshot_IsEquivalentTo_AnchorRenamedOrAliasContentChanged_FollowsTheContent()
    {
        // Arrange: a renamed anchor, and an anchor whose content differs only under YAML 1.2
        const string anchored = "a: &x yes\nb: *x\n";
        const string renamed = "a: &y yes\nb: *y\n";
        const string rewritten = "a: &x true\nb: *x\n";

        // Act and assert: the rename is the same data; the rewrite is the same only for YAML 1.1
        Assert.Multiple(
            () => Assert.True(Equivalent(anchored, renamed, DataRelaxation.None)),
            () => Assert.False(Equivalent(anchored, rewritten, DataRelaxation.None)),
            () => Assert.True(Equivalent(anchored, rewritten, DataRelaxation.Yaml12Values)));
    }

    /// <summary>
    ///     Validates that the merge key is different from a key of another name and from a quoted merge key.
    /// </summary>
    [Fact]
    public void DataSnapshot_IsEquivalentTo_MergeKey_IsDifferentFromOtherKeys()
    {
        // Arrange: a merge key, a plain key, and a quoted key that is text
        const string merge = "base: &b {x: 1}\nuse:\n  <<: *b\n";
        const string plain = "base: &b {x: 1}\nuse:\n  merge: *b\n";
        const string quoted = "base: &b {x: 1}\nuse:\n  '<<': *b\n";

        // Act and assert: all three are different, and the merge key equals itself
        Assert.Multiple(
            () => Assert.False(Equivalent(merge, plain)),
            () => Assert.False(Equivalent(merge, quoted)),
            () => Assert.True(Equivalent(merge, "base: &b {x:   1}\nuse:\n  <<:   *b\n")));
    }

    /// <summary>
    ///     Validates that an empty text has no documents and is equivalent to another empty text.
    /// </summary>
    [Fact]
    public void DataSnapshot_TryRead_EmptyText_ReadsNoDocuments()
    {
        // Arrange: an empty text and a text with an empty document
        var empty = DataSnapshot.TryRead(string.Empty);
        var document = Read("a: 1\n");

        // Act and assert: the snapshot exists, equals another empty one, and differs from a document
        Assert.NotNull(empty);
        Assert.Multiple(
            () => Assert.True(empty.IsEquivalentTo(Read(string.Empty), DataRelaxation.None)),
            () => Assert.False(empty.IsEquivalentTo(document, DataRelaxation.None)));
    }

    /// <summary>
    ///     Validates that a text that is not well-formed YAML gives no snapshot.
    /// </summary>
    /// <param name="text">The text.</param>
    [Theory]
    [InlineData("a: [1, 2\n")]
    [InlineData("a: 1\n  b: 2\n")]
    [InlineData("a: 'unterminated\n")]
    [InlineData("a: {b: 1\n")]
    [InlineData("- a\nb: 1\n")]
    [InlineData("a: \"bad \\q escape\"\n")]
    [InlineData("- !<$:?> bar\n")]
    [InlineData("!<a b> x\n")]
    public void DataSnapshot_TryRead_TextWithSyntaxError_ReturnsNull(string text)
    {
        // Arrange: a text that does not parse

        // Act: read it
        var snapshot = DataSnapshot.TryRead(text);

        // Assert: there is no snapshot
        Assert.Null(snapshot);
    }

    /// <summary>
    ///     Validates that a null text and a null snapshot are rejected.
    /// </summary>
    [Fact]
    public void DataSnapshot_NullArguments_ThrowArgumentNullException()
    {
        // Arrange: a snapshot
        var snapshot = Read("a: 1\n");

        // Act and assert: a null text and a null snapshot are rejected
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>(() => DataSnapshot.TryRead(null!)),
            () => Assert.Throws<ArgumentNullException>(() => snapshot.IsEquivalentTo(null!, DataRelaxation.None)));
    }
}
