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
///     Unit tests for <see cref="MappingKeyReader"/>, <see cref="MappingKeys"/>, and <see cref="MappingKeyEntry"/>.
/// </summary>
public class MappingKeyReaderTests
{
    /// <summary>
    ///     Reads the mappings of a text.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <returns>The token view and the mappings.</returns>
    private static (TokenStream Stream, IReadOnlyList<MappingKeys> Mappings) Read(string text)
    {
        var stream = SourceDocument.Create(text).Tokens;
        return (stream, MappingKeyReader.Read(stream));
    }

    /// <summary>
    ///     Describes the keys of a mapping, with <c>?</c> for an entry whose key is not a scalar.
    /// </summary>
    /// <param name="mapping">The mapping.</param>
    /// <returns>The keys in order.</returns>
    private static List<string> Keys(MappingKeys mapping) => [.. mapping.Entries.Select(e => e.Key ?? "?")];

    /// <summary>
    ///     Validates that a block mapping is read with its keys in order, and that the tokens of the mapping are its extent.
    /// </summary>
    [Fact]
    public void MappingKeyReader_Read_BlockMapping_ReturnsKeysInOrderAndExtent()
    {
        // Arrange: a block mapping of three entries
        var (stream, mappings) = Read(Yaml.Lines("a: 1", "b: 2", "c: 3"));

        // Act: nothing more

        // Assert: one mapping that starts with the block mapping start and ends with the block end
        var mapping = Assert.Single(mappings);
        Assert.Multiple(
            () => Assert.Equal(["a", "b", "c"], Keys(mapping)),
            () => Assert.False(mapping.IsFlow),
            () => Assert.Equal(TokenKind.BlockMappingStart, stream.Tokens[mapping.StartTokenIndex].Kind),
            () => Assert.Equal(TokenKind.BlockEnd, stream.Tokens[mapping.EndTokenIndex].Kind));
    }

    /// <summary>
    ///     Validates that a flow mapping is read, and that the comma that follows an entry is not part of it.
    /// </summary>
    [Fact]
    public void MappingKeyReader_Read_FlowMapping_EntriesEndBeforeTheComma()
    {
        // Arrange: a flow mapping of two entries
        var (stream, mappings) = Read("{a: 1, b: 2}\n");

        // Act: nothing more

        // Assert: the first entry ends at the comma, and the second at the closing brace
        var mapping = Assert.Single(mappings);
        Assert.Multiple(
            () => Assert.True(mapping.IsFlow),
            () => Assert.Equal(["a", "b"], Keys(mapping)),
            () => Assert.Equal(TokenKind.FlowEntry, stream.Tokens[mapping.Entries[0].EndTokenIndex].Kind),
            () => Assert.Equal(TokenKind.FlowMappingEnd, stream.Tokens[mapping.Entries[1].EndTokenIndex].Kind),
            () => Assert.Equal(mapping.EndTokenIndex, mapping.Entries[1].EndTokenIndex));
    }

    /// <summary>
    ///     Validates that the entry ends where the next entry starts, whatever the value of the entry holds.
    /// </summary>
    [Fact]
    public void MappingKeyReader_Read_EntryWithNestedValue_EndsAtTheNextKey()
    {
        // Arrange: a mapping whose first value holds a mapping and a sequence
        var (stream, mappings) = Read(Yaml.Lines("a:", "  b: 1", "  c:", "    - x", "d: 2"));

        // Act: nothing more

        // Assert: the outer entry a spans the inner mapping, and the inner mapping is listed after the outer one
        Assert.Equal(2, mappings.Count);
        var outer = mappings[0];
        var inner = mappings[1];
        Assert.Multiple(
            () => Assert.Equal(["a", "d"], Keys(outer)),
            () => Assert.Equal(["b", "c"], Keys(inner)),
            () => Assert.Equal(outer.Entries[1].KeyTokenIndex, outer.Entries[0].EndTokenIndex),
            () => Assert.True(outer.Entries[0].KeyTokenIndex < inner.StartTokenIndex),
            () => Assert.True(inner.EndTokenIndex < outer.Entries[0].EndTokenIndex),
            () => Assert.Equal("d", stream.Tokens[outer.Entries[1].ScalarTokenIndex].Value));
    }

    /// <summary>
    ///     Validates that a key that is not a scalar that directly follows the key token has no key text.
    /// </summary>
    [Theory]
    [InlineData("&x a: 1\n")]
    [InlineData("!!str a: 1\n")]
    [InlineData("? [a]\n: 1\n")]
    [InlineData("? {a: 1}\n: 1\n")]
    [InlineData("*x : 1\n")]
    public void MappingKeyReader_Read_KeyThatIsNotAPlainScalar_HasNoKeyText(string text)
    {
        // Arrange: a key with an anchor, a tag, a collection, or an alias

        // Act: read the mappings
        var (_, mappings) = Read(text);

        // Assert: the first mapping has one entry whose key has no text and no scalar token
        var entry = Assert.Single(mappings[0].Entries);
        Assert.Null(entry.Key);
        Assert.Equal(-1, entry.ScalarTokenIndex);
    }

    /// <summary>
    ///     Validates that quoted and explicit keys are keys with their decoded value.
    /// </summary>
    [Fact]
    public void MappingKeyReader_Read_QuotedAndExplicitKeys_UseTheDecodedValue()
    {
        // Arrange: keys written in the four ways that give scalars
        var (stream, mappings) = Read(Yaml.Lines("a: 1", "\"b\": 2", "'c': 3", "? d", ": 4", "\"e\\tf\": 5"));

        // Act: nothing more

        // Assert: the decoded keys, with the explicit key starting at its question mark
        var mapping = Assert.Single(mappings);
        Assert.Multiple(
            () => Assert.Equal(["a", "b", "c", "d", "e\tf"], Keys(mapping)),
            () => Assert.True(stream.Tokens[mapping.Entries[3].KeyTokenIndex].IsExplicitKey),
            () => Assert.False(stream.Tokens[mapping.Entries[0].KeyTokenIndex].IsExplicitKey));
    }

    /// <summary>
    ///     Validates that the single pairs of a flow sequence are not mappings.
    /// </summary>
    [Fact]
    public void MappingKeyReader_Read_PairsInFlowSequence_AreNotMappings()
    {
        // Arrange: a flow sequence of single pairs, and a mapping inside a flow sequence
        var (_, mappings) = Read("[a: 1, b: 2, {c: 3}]\n");

        // Act: nothing more

        // Assert: only the flow mapping is a mapping
        var mapping = Assert.Single(mappings);
        Assert.Equal(["c"], Keys(mapping));
    }

    /// <summary>
    ///     Validates that mappings in a sequence, in several documents, and nested are all listed outer before inner.
    /// </summary>
    [Fact]
    public void MappingKeyReader_Read_SequencesAndDocuments_ListsEveryMappingInStartOrder()
    {
        // Arrange: a sequence of mappings, a second document, and a mapping in a mapping
        var (_, mappings) = Read(Yaml.Lines("- a: 1", "  b:", "    c: 2", "- d: 3", "---", "e: 4"));

        // Act: nothing more

        // Assert: the keys of each mapping in the order in which the mappings start
        Assert.Equal([["a", "b"], ["c"], ["d"], ["e"]], mappings.Select(Keys));
    }

    /// <summary>
    ///     Validates that a text without a mapping has none.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("# only a comment\n")]
    [InlineData("- a\n- b\n")]
    [InlineData("a\n")]
    [InlineData("[a, b]\n")]
    public void MappingKeyReader_Read_NoMapping_ReturnsNothing(string text)
    {
        // Arrange: an empty text, a comment, a sequence, a scalar, and a flow sequence

        // Act: read the mappings
        var (_, mappings) = Read(text);

        // Assert: none
        Assert.Empty(mappings);
    }

    /// <summary>
    ///     Validates that a mapping that a syntax error leaves open ends where the checked tokens end.
    /// </summary>
    [Fact]
    public void MappingKeyReader_Read_ScannerFailure_OpenMappingEndsAtTheCheckedTokens()
    {
        // Arrange: a mapping whose scanner fails in the last entry
        var (stream, mappings) = Read("a: 1\nb: 2\nc: 3\nd: 'x\n");

        // Act: nothing more

        // Assert: the mapping ends at the number of checked tokens, and its last entry ends there too
        var mapping = Assert.Single(mappings);
        Assert.Multiple(
            () => Assert.NotNull(stream.Failure),
            () => Assert.Equal(stream.CheckedCount, mapping.EndTokenIndex),
            () => Assert.Equal(["a", "b", "c", "?"], Keys(mapping)),
            () => Assert.Equal(stream.CheckedCount, mapping.Entries[^1].EndTokenIndex));
    }

    /// <summary>
    ///     Validates that a key whose scalar is not among the checked tokens has no key text, because the scanner
    ///     can still hold back what the scalar is.
    /// </summary>
    [Fact]
    public void MappingKeyReader_Read_KeyScalarBeyondTheCheckedTokens_HasNoKeyText()
    {
        // Arrange: a key at the end of the checked tokens, whose scalar is one of the last two tokens
        var (stream, mappings) = Read("a: 1\nb: 'x\n");

        // Act: nothing more

        // Assert: the first key is read; the last entry is there but without a key text and scalar
        var mapping = Assert.Single(mappings);
        var last = mapping.Entries[^1];
        Assert.Multiple(
            () => Assert.NotNull(stream.Failure),
            () => Assert.Equal(["a", "?"], Keys(mapping)),
            () => Assert.True(last.KeyTokenIndex < stream.CheckedCount),
            () => Assert.Equal(-1, last.ScalarTokenIndex));
    }

    /// <summary>
    ///     Validates that the entries are the same for line feed and carriage return line feed endings.
    /// </summary>
    [Fact]
    public void MappingKeyReader_Read_CrlfAndLf_GiveSameKeys()
    {
        // Arrange: the same document with both line endings
        var (_, lf) = Read(Yaml.Lines("a: 1", "b: 2"));
        var (_, crlf) = Read(Yaml.LinesCrlf("a: 1", "b: 2"));

        // Act: nothing more

        // Assert: the same keys
        Assert.Equal(lf.Select(Keys), crlf.Select(Keys));
    }

    /// <summary>
    ///     Validates that the reader rejects a null token view.
    /// </summary>
    [Fact]
    public void MappingKeyReader_Read_NullStream_ThrowsArgumentNullException()
    {
        // Arrange: no setup required

        // Act and assert: a null token view is rejected, naming the argument
        var exception = Assert.Throws<ArgumentNullException>(() => MappingKeyReader.Read(null!));
        Assert.Equal("stream", exception.ParamName);
    }
}
