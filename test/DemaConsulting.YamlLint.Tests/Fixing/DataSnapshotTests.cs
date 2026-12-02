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

        // Act and assert: the data is the same
        Assert.True(Equivalent(first, second));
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

        // Act and assert: they are equivalent
        Assert.True(Equivalent(firstText, secondText));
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
    ///     Validates that a removed duplicate key keeps the data only with the duplicate keys relaxation, and that the last value wins.
    /// </summary>
    [Fact]
    public void DataSnapshot_IsEquivalentTo_DuplicateKeyRemoved_EquivalentOnlyWithDuplicateKeysRelaxation()
    {
        // Arrange: a mapping that repeats a key and the mapping that keeps its last value
        const string duplicated = "a: 1\nb: 2\na: 3\n";
        const string deduplicated = "b: 2\na: 3\n";

        // Act and assert: equivalent with the duplicate keys relaxation only
        Assert.Multiple(
            () => Assert.False(Equivalent(duplicated, deduplicated, DataRelaxation.None)),
            () => Assert.False(Equivalent(duplicated, deduplicated, DataRelaxation.KeyOrder)),
            () => Assert.True(Equivalent(duplicated, deduplicated, DataRelaxation.DuplicateKeys)),
            () => Assert.True(Equivalent(duplicated, deduplicated, DataRelaxation.DuplicateKeys | DataRelaxation.KeyOrder)));
    }

    /// <summary>
    ///     Validates that the duplicate keys relaxation alone does not allow unique keys to change their order.
    /// </summary>
    [Fact]
    public void DataSnapshot_IsEquivalentTo_UniqueKeysReorderedWithDuplicateKeysRelaxation_ReturnsFalse()
    {
        // Arrange: a mapping and the same mapping with its unique keys in another order
        const string first = "b: 2\na: 1\n";
        const string reordered = "a: 1\nb: 2\n";

        // Act and assert: different with the duplicate keys relaxation, equivalent only with the key order relaxation
        Assert.Multiple(
            () => Assert.False(Equivalent(first, reordered, DataRelaxation.DuplicateKeys)),
            () => Assert.True(Equivalent(first, reordered, DataRelaxation.KeyOrder)),
            () => Assert.True(Equivalent(first, reordered, DataRelaxation.DuplicateKeys | DataRelaxation.KeyOrder)));
    }

    /// <summary>
    ///     Validates that removing a duplicate key and moving another key at once is detected with the duplicate keys relaxation alone.
    /// </summary>
    [Fact]
    public void DataSnapshot_IsEquivalentTo_DuplicateKeyRemovedAndKeysReordered_ReturnsFalseWithDuplicateKeysRelaxation()
    {
        // Arrange: a mapping that repeats a key, and the mapping that keeps the last value but moves it to the front
        const string duplicated = "a: 1\nb: 2\na: 3\n";
        const string moved = "a: 3\nb: 2\n";

        // Act and assert: the remaining key keeps the place of its last occurrence only
        Assert.Multiple(
            () => Assert.False(Equivalent(duplicated, moved, DataRelaxation.DuplicateKeys)),
            () => Assert.True(Equivalent(duplicated, moved, DataRelaxation.DuplicateKeys | DataRelaxation.KeyOrder)));
    }
    /// <summary>
    ///     Validates that keeping the first value of a duplicate key is not the same data, as a loader keeps the last.
    /// </summary>
    [Fact]
    public void DataSnapshot_IsEquivalentTo_DuplicateKeyKeepingFirstValue_ReturnsFalse()
    {
        // Arrange: a mapping that repeats a key and a mapping that keeps the first value
        const string duplicated = "a: 1\na: 2\n";
        const string firstKept = "a: 1\n";

        // Act and assert: they are different even with the relaxation
        Assert.False(Equivalent(duplicated, firstKept, DataRelaxation.DuplicateKeys));
    }

    /// <summary>
    ///     Validates that the duplicate keys relaxation collapses duplicates in nested mappings too.
    /// </summary>
    [Fact]
    public void DataSnapshot_IsEquivalentTo_NestedDuplicateKey_IsCollapsedWithDuplicateKeysRelaxation()
    {
        // Arrange: nested mappings with a repeated key
        const string duplicated = "m:\n  a: 1\n  a: 2\n";
        const string deduplicated = "m:\n  a: 2\n";

        // Act and assert: equivalent with the relaxation only
        Assert.Multiple(
            () => Assert.False(Equivalent(duplicated, deduplicated)),
            () => Assert.True(Equivalent(duplicated, deduplicated, DataRelaxation.DuplicateKeys)));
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
