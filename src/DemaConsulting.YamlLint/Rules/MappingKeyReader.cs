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

namespace DemaConsulting.YamlLint.Rules;

/// <summary>
///     Reads the mappings of the token view and the keys of each: the shared walk of the rules that compare the
///     keys of a mapping (<c>key-duplicates</c> and <c>key-ordering</c>), and the source of the entry spans that a
///     fixer needs.
/// </summary>
/// <remarks>
///     <para>
///         The reader follows the nesting of collections with a stack of the collections that are open, as
///         yamllint does. A key token starts an entry only when the innermost open collection is a mapping, so
///         the key of a single pair inside a flow sequence (<c>[a: 1]</c>) is not an entry of a mapping. A key
///         is the scalar that directly follows the key token; a key that has an anchor or a tag in front of its
///         scalar, an alias, or a collection is an entry without a <see cref="MappingKeyEntry.Key"/>, which the
///         rules ignore as yamllint does. A key written as a quoted scalar or as a block scalar of an explicit
///         key is compared by its decoded value, so <c>a</c> and <c>"a"</c> are the same key.
///     </para>
///     <para>
///         Only the tokens that the stream allows rules to check are read (see
///         <see cref="TokenStream.CheckedCount"/>); a mapping that is still open there ends at that count. The
///         mappings are listed in the order in which they start, outer before inner. The reader is stateless and
///         safe for concurrent use; the results are immutable.
///     </para>
/// </remarks>
internal static class MappingKeyReader
{
    /// <summary>
    ///     Reads the mappings of a token view.
    /// </summary>
    /// <param name="stream">The token view. Must not be <see langword="null"/>.</param>
    /// <returns>The mappings in the order in which they start; empty when the text has no mapping.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="stream"/> is <see langword="null"/>.</exception>
    public static IReadOnlyList<MappingKeys> Read(TokenStream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        var finished = new List<(int Order, MappingKeys Mapping)>();
        var stack = new Stack<Frame>();
        var order = 0;
        var count = stream.CheckedCount;
        for (var i = 0; i < count; i++)
        {
            switch (stream.Tokens[i].Kind)
            {
                case TokenKind.BlockMappingStart:
                case TokenKind.FlowMappingStart:
                    stack.Push(new Frame(true, i, stream.Tokens[i].Kind == TokenKind.FlowMappingStart, order++));
                    break;
                case TokenKind.BlockSequenceStart:
                case TokenKind.FlowSequenceStart:
                    stack.Push(new Frame(false, i, false, order++));
                    break;
                case TokenKind.BlockEnd:
                case TokenKind.FlowMappingEnd:
                case TokenKind.FlowSequenceEnd:
                    if (stack.Count > 0)
                    {
                        Finish(stack.Pop(), i, finished);
                    }

                    break;
                case TokenKind.Key:
                    if (stack.Count > 0 && stack.Peek().IsMapping)
                    {
                        stack.Peek().Open(stream, i);
                    }

                    break;
                case TokenKind.FlowEntry:
                    if (stack.Count > 0 && stack.Peek().IsMapping)
                    {
                        stack.Peek().CloseEntry(i);
                    }

                    break;
            }
        }

        // The mappings that a syntax error left open end where the checked tokens end
        while (stack.Count > 0)
        {
            Finish(stack.Pop(), count, finished);
        }

        return finished.OrderBy(f => f.Order).Select(f => f.Mapping).ToList().AsReadOnly();
    }

    /// <summary>
    ///     Closes a collection and keeps it when it is a mapping.
    /// </summary>
    /// <param name="frame">The collection.</param>
    /// <param name="end">The index of the token that ends it.</param>
    /// <param name="finished">The mappings that are complete, with the order in which they started.</param>
    private static void Finish(Frame frame, int end, List<(int Order, MappingKeys Mapping)> finished)
    {
        if (!frame.IsMapping)
        {
            return;
        }

        frame.CloseEntry(end);
        finished.Add((frame.Order, new MappingKeys(frame.StartIndex, end, frame.IsFlow, frame.Entries.AsReadOnly())));
    }

    /// <summary>
    ///     A collection that is open while the tokens are read.
    /// </summary>
    private sealed class Frame
    {
        /// <summary>
        ///     The index of the key token of the entry that is open, or -1.
        /// </summary>
        private int _openKey = -1;

        /// <summary>
        ///     The index of the scalar of the open entry, or -1.
        /// </summary>
        private int _openScalar = -1;

        /// <summary>
        ///     The decoded key of the open entry, or <see langword="null"/>.
        /// </summary>
        private string? _openText;

        /// <summary>
        ///     Initializes a new instance of the <see cref="Frame"/> class.
        /// </summary>
        /// <param name="isMapping">Whether the collection is a mapping.</param>
        /// <param name="startIndex">The index of the token that starts it.</param>
        /// <param name="isFlow">Whether it is written with braces.</param>
        /// <param name="order">The number of collections that started before it.</param>
        public Frame(bool isMapping, int startIndex, bool isFlow, int order)
        {
            IsMapping = isMapping;
            StartIndex = startIndex;
            IsFlow = isFlow;
            Order = order;
        }

        /// <summary>
        ///     Gets a value indicating whether the collection is a mapping.
        /// </summary>
        public bool IsMapping { get; }

        /// <summary>
        ///     Gets the index of the token that starts the collection.
        /// </summary>
        public int StartIndex { get; }

        /// <summary>
        ///     Gets a value indicating whether the collection is written with braces.
        /// </summary>
        public bool IsFlow { get; }

        /// <summary>
        ///     Gets the number of collections that started before this one.
        /// </summary>
        public int Order { get; }

        /// <summary>
        ///     Gets the entries that are complete.
        /// </summary>
        public List<MappingKeyEntry> Entries { get; } = [];

        /// <summary>
        ///     Starts an entry at a key token and ends the entry that was open.
        /// </summary>
        /// <param name="stream">The token view.</param>
        /// <param name="keyIndex">The index of the key token; it also ends the entry that was open.</param>
        public void Open(TokenStream stream, int keyIndex)
        {
            CloseEntry(keyIndex);
            _openKey = keyIndex;
            _openScalar = -1;
            _openText = null;

            // Only a scalar that directly follows the key token is a key that the rules compare
            if (keyIndex + 1 < stream.Tokens.Count && stream.Tokens[keyIndex + 1].Kind == TokenKind.Scalar)
            {
                _openScalar = keyIndex + 1;
                _openText = stream.Tokens[keyIndex + 1].Value;
            }
        }

        /// <summary>
        ///     Ends the entry that is open, if any.
        /// </summary>
        /// <param name="end">The index of the first token after the entry.</param>
        public void CloseEntry(int end)
        {
            if (_openKey < 0)
            {
                return;
            }

            Entries.Add(new MappingKeyEntry(_openKey, _openScalar, _openText, end));
            _openKey = -1;
        }
    }
}
