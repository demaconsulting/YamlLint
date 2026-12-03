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
///         under YAML 1.1 and, separately, under the core schema of YAML 1.2; any other scalar by its text), the
///         entries of a mapping in order, and the structure of
///         anchors and aliases (an alias is the content of the node that it refers to, so renaming an anchor
///         and its aliases, or moving or removing other entries, keeps the snapshot). A core tag that only states
///         what a scalar already is (<c>!!bool true</c>, <c>!!str text</c>) is the same as the plain spelling. It leaves out what a loader does not see: comments, the style of a
///         scalar or collection, the spacing, the document markers, and the names of anchors.
///     </para>
///     <para>
///         <see cref="IsEquivalentTo"/> compares two snapshots under both schemas; a <see cref="DataRelaxation"/>
///         lets an unsafe rule that rewrites the data on purpose declare that difference. The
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
            using var reader = new StringReader(text);
            var parser = new Parser(reader);
            while (parser.MoveNext())
            {
                builder.Add(parser.Current!);
            }
        }
        catch (Exception exception) when (TokenFailure.IsParserFailure(exception))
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
    ///     The differences that are allowed. With <see cref="DataRelaxation.KeyOrder"/> the entries of a mapping
    ///     are compared without regard to their order, and with <see cref="DataRelaxation.Yaml12Values"/> only the
    ///     YAML 1.1 reading of the scalars is compared; without it both readings must be identical.
    /// </param>
    /// <returns><see langword="true"/> when both snapshots describe the same data.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="other"/> is <see langword="null"/>.</exception>
    public bool IsEquivalentTo(DataSnapshot other, DataRelaxation relaxation)
    {
        ArgumentNullException.ThrowIfNull(other);
        return string.Equals(Describe(relaxation, false), other.Describe(relaxation, false), StringComparison.Ordinal)
            && (relaxation.HasFlag(DataRelaxation.Yaml12Values)
                || string.Equals(Describe(relaxation, true), other.Describe(relaxation, true), StringComparison.Ordinal));
    }

    /// <summary>
    ///     Writes the canonical description of the data, which is equal for equal data.
    /// </summary>
    /// <param name="relaxation">The allowed differences, which the description leaves out.</param>
    /// <param name="yaml12">Whether the scalars are read under YAML 1.2 instead of YAML 1.1.</param>
    /// <returns>The description.</returns>
    private string Describe(DataRelaxation relaxation, bool yaml12)
    {
        var builder = new StringBuilder();
        var context = new DescribeContext(relaxation, yaml12);
        foreach (var document in _documents)
        {
            builder.Append('<').Append(document.Describe(context)).Append('>');
        }

        return builder.ToString();
    }

    /// <summary>
    ///     The state of one description of a snapshot: the allowed differences, the reading of the scalars, and the
    ///     descriptions of the nodes that aliases refer to, which are written once and then shared.
    /// </summary>
    private sealed class DescribeContext
    {
        /// <summary>
        ///     The descriptions of the nodes that an alias refers to, as digests.
        /// </summary>
        private readonly Dictionary<DataNode, string> _digests = [];

        /// <summary>
        ///     The nodes whose description is being written.
        /// </summary>
        private readonly HashSet<DataNode> _active = [];

        /// <summary>
        ///     Initializes a new instance of the <see cref="DescribeContext"/> class.
        /// </summary>
        /// <param name="relaxation">The allowed differences.</param>
        /// <param name="yaml12">Whether the scalars are read under YAML 1.2.</param>
        public DescribeContext(DataRelaxation relaxation, bool yaml12)
        {
            Relaxation = relaxation;
            Yaml12 = yaml12;
        }

        /// <summary>
        ///     Gets the allowed differences.
        /// </summary>
        public DataRelaxation Relaxation { get; }

        /// <summary>
        ///     Gets a value that tells whether the scalars are read under YAML 1.2 instead of YAML 1.1.
        /// </summary>
        public bool Yaml12 { get; }

        /// <summary>
        ///     Gets the digest of the description of the node that an alias refers to.
        /// </summary>
        /// <param name="target">The node.</param>
        /// <returns>The digest; a fixed word for a node that contains the alias itself.</returns>
        public string DigestOf(DataNode target)
        {
            if (_digests.TryGetValue(target, out var known))
            {
                return known;
            }

            // A node that refers to itself has no finite description
            if (!_active.Add(target))
            {
                return "cycle";
            }

            var description = target.Describe(this);
            _active.Remove(target);
            var digest = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(description)));
            _digests[target] = digest;
            return digest;
        }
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
        /// <param name="tag">The tag under YAML 1.1, empty when there is none.</param>
        /// <param name="value">The canonical value of a scalar under YAML 1.1; empty for the other kinds.</param>
        /// <param name="tag12">The tag under YAML 1.2; <see langword="null"/> when it is the one of YAML 1.1.</param>
        /// <param name="value12">The canonical value of a scalar under YAML 1.2; <see langword="null"/> when it is the one of YAML 1.1.</param>
        public DataNode(char kind, string tag, string value, string? tag12 = null, string? value12 = null)
        {
            Kind = kind;
            Tag = tag;
            Value = value;
            Tag12 = tag12 ?? tag;
            Value12 = value12 ?? value;
        }

        /// <summary>
        ///     Gets the kind: <c>s</c> for a scalar, <c>q</c> for a sequence, <c>m</c> for a mapping, <c>a</c> for an alias.
        /// </summary>
        public char Kind { get; }

        /// <summary>
        ///     Gets the tag under YAML 1.1; empty when the node has none.
        /// </summary>
        public string Tag { get; }

        /// <summary>
        ///     Gets the canonical value of a scalar under YAML 1.1.
        /// </summary>
        public string Value { get; }

        /// <summary>
        ///     Gets the tag under YAML 1.2; empty when the node has none.
        /// </summary>
        public string Tag12 { get; }

        /// <summary>
        ///     Gets the canonical value of a scalar under YAML 1.2.
        /// </summary>
        public string Value12 { get; }

        /// <summary>
        ///     Gets or sets the node that an alias refers to, or <see langword="null"/> when its anchor is not known.
        /// </summary>
        public DataNode? Target { get; set; }

        /// <summary>
        ///     Gets the child nodes.
        /// </summary>
        public List<DataNode> Children => _children;

        /// <summary>
        ///     Writes the canonical description of the node and of everything below it.
        /// </summary>
        /// <param name="context">The state of the description.</param>
        /// <returns>The description.</returns>
        public string Describe(DescribeContext context)
        {
            var builder = new StringBuilder();
            Write(builder, context);
            return builder.ToString();
        }

        /// <summary>
        ///     Writes the description of the node into a builder.
        /// </summary>
        /// <param name="builder">The builder.</param>
        /// <param name="context">The state of the description.</param>
        private void Write(StringBuilder builder, DescribeContext context)
        {
            // The tag and the length prefixes keep the description unambiguous
            var tag = context.Yaml12 ? Tag12 : Tag;
            if (tag.Length > 0)
            {
                builder.Append('!').Append(tag.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(tag);
            }

            switch (Kind)
            {
                case 's':
                    var value = context.Yaml12 ? Value12 : Value;
                    builder.Append(Kind).Append(value.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(value);
                    break;
                case 'a':
                    // An alias is what it refers to, so that moving or removing other entries does not change it
                    builder.Append(Kind).Append(Target is null ? "-1" : context.DigestOf(Target));
                    break;
                case 'q':
                    builder.Append('[');
                    foreach (var child in _children)
                    {
                        child.Write(builder, context);
                    }

                    builder.Append(']');
                    break;
                default:
                    WriteMapping(builder, context);
                    break;
            }
        }

        /// <summary>
        ///     Writes the description of a mapping, in entry order unless the relaxation allows another order.
        /// </summary>
        /// <param name="builder">The builder.</param>
        /// <param name="context">The state of the description.</param>
        private void WriteMapping(StringBuilder builder, DescribeContext context)
        {
            var relaxation = context.Relaxation;
            var entries = new List<(string Key, string Value)>();
            for (var i = 0; i + 1 < _children.Count; i += 2)
            {
                entries.Add((_children[i].Describe(context), _children[i + 1].Describe(context)));
            }

            // A loader keeps the last value of a repeated key, but no fix may remove one: the entries are compared as
            // they are. The order of the entries is data unless the key order relaxation allows another order
            if (relaxation.HasFlag(DataRelaxation.KeyOrder))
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
        ///     The start of the tags of the YAML core schema.
        /// </summary>
        private const string CoreTagPrefix = "tag:yaml.org,2002:";

        /// <summary>
        ///     The collections that are open, innermost last.
        /// </summary>
        private readonly Stack<DataNode> _open = new();

        /// <summary>
        ///     The latest node that carries each anchor name.
        /// </summary>
        private readonly Dictionary<string, DataNode> _anchors = new(StringComparer.Ordinal);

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
                    var (scalarTag, scalarValue) = Resolve(scalar, ScalarResolver.Canonical);
                    var (scalarTag12, scalarValue12) = Resolve(scalar, ScalarResolver.CanonicalYaml12);
                    Attach(new DataNode('s', scalarTag, scalarValue, scalarTag12, scalarValue12), scalar);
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
                    // An alias is the node that it refers to, or nothing when its anchor is not known
                    var aliasNode = new DataNode('a', string.Empty, string.Empty)
                    {
                        Target = _anchors.TryGetValue(alias.Value.Value, out var found) ? found : null
                    };
                    Attach(aliasNode, null);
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
        ///     Gets the tag and the canonical value of a scalar event.
        /// </summary>
        /// <param name="scalar">The event.</param>
        /// <param name="canonical">The resolution of a plain scalar: YAML 1.1 or the core schema of YAML 1.2.</param>
        /// <returns>
        ///     The resolved value for a plain scalar without a tag, and <c>str:</c> and the text for any other
        ///     scalar, which a loader always reads as text. A tag of the core schema that says what the scalar is
        ///     anyway (<c>!!str</c>, or <c>!!bool</c>, <c>!!int</c>, <c>!!float</c>, and <c>!!null</c> on a scalar that
        ///     resolves to that type) is dropped, so that the explicit and the implicit spelling are one value.
        /// </returns>
        private static (string Tag, string Value) Resolve(Scalar scalar, Func<string, string> canonical)
        {
            var implicitValue = scalar.Style == ScalarStyle.Plain ? canonical(scalar.Value) : "str:" + scalar.Value;
            if (scalar.Tag.IsEmpty)
            {
                return (string.Empty, implicitValue);
            }

            // Any other tag decides the type of the scalar, which is kept as written
            var tag = scalar.Tag.Value;
            if (!tag.StartsWith(CoreTagPrefix, StringComparison.Ordinal))
            {
                return (tag, scalar.Value);
            }

            var type = tag[CoreTagPrefix.Length..];
            if (type == "str")
            {
                return (string.Empty, "str:" + scalar.Value);
            }

            var agrees = scalar.Style == ScalarStyle.Plain
                && ((type == "bool" && implicitValue.StartsWith("bool:", StringComparison.Ordinal))
                    || (type == "int" && implicitValue.StartsWith("int:", StringComparison.Ordinal))
                    || (type == "float" && implicitValue.StartsWith("float:", StringComparison.Ordinal))
                    || (type == "null" && implicitValue == "null"));
            return agrees ? (string.Empty, implicitValue) : (tag, scalar.Value);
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
                _anchors[source.Anchor.Value] = node;
            }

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
