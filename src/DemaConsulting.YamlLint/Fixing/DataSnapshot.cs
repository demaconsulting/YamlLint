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

using System.Globalization;
using System.Text;
using DemaConsulting.YamlLint.Rules;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace DemaConsulting.YamlLint.Fixing;

/// <summary>
///     The data that a YAML text loads to, in a form that two texts can be compared by: the parse-equivalence
///     check that guards every fixing pass.
/// </summary>
/// <remarks>
///     <para>
///         The snapshot is read from the events of YamlDotNet's parser and keeps what a loader sees: the
///         documents, the kind of every node, its tag, the value of every scalar (a plain scalar as it resolves
///         under YAML 1.1, any other scalar by its text), the entries of a mapping in order, and the structure of
///         anchors and aliases (an alias is the position of the node that it refers to, so renaming an anchor
///         and its aliases keeps the snapshot). It leaves out what a loader does not see: comments, the style of a
///         scalar or collection, the spacing, the document markers, and the names of anchors.
///     </para>
///     <para>
///         <see cref="IsEquivalentTo"/> compares two snapshots; a <see cref="DataRelaxation"/> lets a rule that
///         rewrites the data on purpose, in a way that a loader does not notice, declare that difference. The
///         class is immutable once read and safe for concurrent use.
///     </para>
/// </remarks>
internal sealed class DataSnapshot
{
    /// <summary>
    ///     The root nodes of the documents of the stream.
    /// </summary>
    private readonly List<DataNode> _documents;

    /// <summary>
    ///     Initializes a new instance of the <see cref="DataSnapshot"/> class.
    /// </summary>
    /// <param name="documents">The root nodes of the documents.</param>
    private DataSnapshot(List<DataNode> documents) => _documents = documents;

    /// <summary>
    ///     Reads the data of a text.
    /// </summary>
    /// <param name="text">The YAML text. Must not be <see langword="null"/>.</param>
    /// <returns>The snapshot, or <see langword="null"/> when the text is not well-formed YAML.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="text"/> is <see langword="null"/>.</exception>
    public static DataSnapshot? TryRead(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var builder = new SnapshotBuilder();
        try
        {
            var parser = new Parser(new StringReader(text));
            while (parser.MoveNext())
            {
                builder.Add(parser.Current!);
            }
        }
        catch (Exception exception) when (exception is YamlException or InvalidOperationException)
        {
            return null;
        }

        return new DataSnapshot(builder.Documents);
    }

    /// <summary>
    ///     Compares this snapshot with another one.
    /// </summary>
    /// <param name="other">The other snapshot. Must not be <see langword="null"/>.</param>
    /// <param name="relaxation">
    ///     The differences that are allowed. With <see cref="DataRelaxation.KeyOrder"/> or
    ///     <see cref="DataRelaxation.DuplicateKeys"/> the entries of a mapping are compared without regard to
    ///     their order, and with <see cref="DataRelaxation.DuplicateKeys"/> a key that occurs more than once
    ///     counts once, with its last value.
    /// </param>
    /// <returns><see langword="true"/> when both snapshots describe the same data.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="other"/> is <see langword="null"/>.</exception>
    public bool IsEquivalentTo(DataSnapshot other, DataRelaxation relaxation)
    {
        ArgumentNullException.ThrowIfNull(other);
        return string.Equals(Describe(relaxation), other.Describe(relaxation), StringComparison.Ordinal);
    }

    /// <summary>
    ///     Writes the canonical description of the data, which is equal for equal data.
    /// </summary>
    /// <param name="relaxation">The allowed differences, which the description leaves out.</param>
    /// <returns>The description.</returns>
    private string Describe(DataRelaxation relaxation)
    {
        var builder = new StringBuilder();
        foreach (var document in _documents)
        {
            builder.Append('<').Append(document.Describe(relaxation)).Append('>');
        }

        return builder.ToString();
    }

    /// <summary>
    ///     One node of the data: a scalar, a sequence, a mapping, or an alias.
    /// </summary>
    private sealed class DataNode
    {
        /// <summary>
        ///     The child nodes: the items of a sequence, or the keys and values of a mapping in turns.
        /// </summary>
        private readonly List<DataNode> _children = [];

        /// <summary>
        ///     Initializes a new instance of the <see cref="DataNode"/> class.
        /// </summary>
        /// <param name="kind">The kind of node.</param>
        /// <param name="tag">The tag, empty when there is none.</param>
        /// <param name="value">The canonical value of a scalar, or the number of the node that an alias refers to.</param>
        public DataNode(char kind, string tag, string value)
        {
            Kind = kind;
            Tag = tag;
            Value = value;
        }

        /// <summary>
        ///     Gets the kind: <c>s</c> for a scalar, <c>q</c> for a sequence, <c>m</c> for a mapping, <c>a</c> for an alias.
        /// </summary>
        public char Kind { get; }

        /// <summary>
        ///     Gets the tag; empty when the node has none.
        /// </summary>
        public string Tag { get; }

        /// <summary>
        ///     Gets the canonical value of a scalar, or the target of an alias.
        /// </summary>
        public string Value { get; }

        /// <summary>
        ///     Gets the child nodes.
        /// </summary>
        public List<DataNode> Children => _children;

        /// <summary>
        ///     Writes the canonical description of the node and of everything below it.
        /// </summary>
        /// <param name="relaxation">The allowed differences.</param>
        /// <returns>The description.</returns>
        public string Describe(DataRelaxation relaxation)
        {
            var builder = new StringBuilder();
            Write(builder, relaxation);
            return builder.ToString();
        }

        /// <summary>
        ///     Writes the description of the node into a builder.
        /// </summary>
        /// <param name="builder">The builder.</param>
        /// <param name="relaxation">The allowed differences.</param>
        private void Write(StringBuilder builder, DataRelaxation relaxation)
        {
            // The tag and the length prefixes keep the description unambiguous
            if (Tag.Length > 0)
            {
                builder.Append('!').Append(Tag.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(Tag);
            }

            switch (Kind)
            {
                case 's':
                case 'a':
                    builder.Append(Kind).Append(Value.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(Value);
                    break;
                case 'q':
                    builder.Append('[');
                    foreach (var child in _children)
                    {
                        child.Write(builder, relaxation);
                    }

                    builder.Append(']');
                    break;
                default:
                    WriteMapping(builder, relaxation);
                    break;
            }
        }

        /// <summary>
        ///     Writes the description of a mapping, in entry order unless the relaxation allows another order.
        /// </summary>
        /// <param name="builder">The builder.</param>
        /// <param name="relaxation">The allowed differences.</param>
        private void WriteMapping(StringBuilder builder, DataRelaxation relaxation)
        {
            var entries = new List<(string Key, string Value)>();
            for (var i = 0; i + 1 < _children.Count; i += 2)
            {
                entries.Add((_children[i].Describe(relaxation), _children[i + 1].Describe(relaxation)));
            }

            // A loader keeps the last value of a repeated key, and the key order is only data when it is kept
            if (relaxation.HasFlag(DataRelaxation.DuplicateKeys))
            {
                entries = [.. entries.GroupBy(entry => entry.Key, StringComparer.Ordinal).Select(group => group.Last())];
            }

            if (relaxation != DataRelaxation.None)
            {
                entries = [.. entries.OrderBy(entry => entry.Key, StringComparer.Ordinal)];
            }

            builder.Append('{');
            foreach (var (key, value) in entries)
            {
                builder.Append(key).Append(value);
            }

            builder.Append('}');
        }
    }

    /// <summary>
    ///     Builds the nodes of a snapshot from the events of the parser.
    /// </summary>
    private sealed class SnapshotBuilder
    {
        /// <summary>
        ///     The collections that are open, innermost last.
        /// </summary>
        private readonly Stack<DataNode> _open = new();

        /// <summary>
        ///     The number of the latest node that carries an anchor name.
        /// </summary>
        private readonly Dictionary<string, int> _anchors = new(StringComparer.Ordinal);

        /// <summary>
        ///     The number to give to the next node.
        /// </summary>
        private int _next;

        /// <summary>
        ///     Gets the root nodes of the documents read so far.
        /// </summary>
        public List<DataNode> Documents { get; } = [];

        /// <summary>
        ///     Takes the next event of the parser.
        /// </summary>
        /// <param name="parsingEvent">The event.</param>
        public void Add(ParsingEvent parsingEvent)
        {
            switch (parsingEvent)
            {
                case DocumentStart:
                    // Anchors do not cross documents
                    _anchors.Clear();
                    break;
                case Scalar scalar:
                    Attach(new DataNode('s', TagOf(scalar), ValueOf(scalar)), scalar);
                    break;
                case SequenceStart sequence:
                    _open.Push(Attach(new DataNode('q', TagOf(sequence), string.Empty), sequence));
                    break;
                case MappingStart mapping:
                    _open.Push(Attach(new DataNode('m', TagOf(mapping), string.Empty), mapping));
                    break;
                case SequenceEnd or MappingEnd:
                    _open.Pop();
                    break;
                case AnchorAlias alias:
                    // An alias is the number of the node that it refers to, or -1 when there is none
                    var target = _anchors.TryGetValue(alias.Value.Value, out var found) ? found : -1;
                    Attach(new DataNode('a', string.Empty, target.ToString(CultureInfo.InvariantCulture)), null);
                    break;
                default:
                    break;
            }
        }

        /// <summary>
        ///     Gets the tag of a node event.
        /// </summary>
        /// <param name="node">The event.</param>
        /// <returns>The tag text, empty when the node has no tag.</returns>
        private static string TagOf(NodeEvent node) => node.Tag.IsEmpty ? string.Empty : node.Tag.Value;

        /// <summary>
        ///     Gets the canonical value of a scalar event.
        /// </summary>
        /// <param name="scalar">The event.</param>
        /// <returns>
        ///     The resolved value for a plain scalar without a tag, and <c>str:</c> and the text for any other
        ///     scalar, which a loader always reads as text.
        /// </returns>
        private static string ValueOf(Scalar scalar)
        {
            // Only a plain scalar without a tag is resolved; a quoted or block scalar is text, and a tag decides
            // the type of a tagged scalar
            if (!scalar.Tag.IsEmpty)
            {
                return scalar.Value;
            }

            return scalar.Style == ScalarStyle.Plain ? ScalarResolver.Canonical(scalar.Value) : "str:" + scalar.Value;
        }

        /// <summary>
        ///     Adds a node below the open collection, or as the root of a document, and records its anchor.
        /// </summary>
        /// <param name="node">The node.</param>
        /// <param name="source">The event of the node, which names its anchor; <see langword="null"/> for an alias.</param>
        /// <returns>The node.</returns>
        private DataNode Attach(DataNode node, NodeEvent? source)
        {
            if (source is not null && !source.Anchor.IsEmpty)
            {
                _anchors[source.Anchor.Value] = _next;
            }

            _next++;
            if (_open.Count > 0)
            {
                _open.Peek().Children.Add(node);
            }
            else
            {
                Documents.Add(node);
            }

            return node;
        }
    }
}
