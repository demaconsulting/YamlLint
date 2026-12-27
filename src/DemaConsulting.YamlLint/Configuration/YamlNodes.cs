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

using System.Runtime.ExceptionServices;
using DemaConsulting.YamlLint.Rules;
using SharpYaml;
using SharpYaml.Events;

namespace DemaConsulting.YamlLint.Configuration;

/// <summary>
///     A node of the YAML text of a configuration: a scalar, a sequence, or a mapping, with the position where it
///     starts.
/// </summary>
/// <remarks>
///     The nodes are the small model that <see cref="SettingsLoader"/> reads a configuration from. They are built
///     by <see cref="YamlNodeReader"/> from the events of the parser, so no part of the YAML library other than its
///     events reaches the loader. The marks count lines and columns from 0, as the library does; the loader reports
///     them from 1.
/// </remarks>
internal abstract class YamlNode
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="YamlNode"/> class.
    /// </summary>
    /// <param name="start">Where the node starts, including its anchor and tag.</param>
    /// <param name="end">Where the node ends.</param>
    /// <param name="tag">The tag of the node; empty when it has none.</param>
    protected YamlNode(Mark start, Mark end, string tag)
    {
        Start = start;
        End = end;
        Tag = tag;
    }

    /// <summary>
    ///     Gets where the node starts.
    /// </summary>
    public Mark Start { get; }

    /// <summary>
    ///     Gets where the node ends.
    /// </summary>
    public Mark End { get; }

    /// <summary>
    ///     Gets the tag of the node; empty when it has none.
    /// </summary>
    public string Tag { get; }
}

/// <summary>
///     A scalar node.
/// </summary>
internal sealed class YamlScalarNode : YamlNode
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="YamlScalarNode"/> class.
    /// </summary>
    /// <param name="value">The text of the scalar, with quotes and escapes resolved.</param>
    /// <param name="style">How the scalar is written.</param>
    /// <param name="tag">The tag of the node; empty when it has none.</param>
    /// <param name="start">Where the node starts.</param>
    /// <param name="end">Where the node ends.</param>
    public YamlScalarNode(string value, ScalarStyle style, string tag, Mark start, Mark end)
        : base(start, end, tag)
    {
        Value = value;
        Style = style;
    }

    /// <summary>
    ///     Gets the text of the scalar.
    /// </summary>
    public string Value { get; }

    /// <summary>
    ///     Gets how the scalar is written.
    /// </summary>
    public ScalarStyle Style { get; }
}

/// <summary>
///     A sequence node.
/// </summary>
internal sealed class YamlSequenceNode : YamlNode
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="YamlSequenceNode"/> class.
    /// </summary>
    /// <param name="tag">The tag of the node; empty when it has none.</param>
    /// <param name="start">Where the node starts.</param>
    /// <param name="end">Where the node ends.</param>
    public YamlSequenceNode(string tag, Mark start, Mark end)
        : base(start, end, tag)
    {
    }

    /// <summary>
    ///     Gets the items in document order.
    /// </summary>
    public List<YamlNode> Children { get; } = [];
}

/// <summary>
///     A mapping node.
/// </summary>
internal sealed class YamlMappingNode : YamlNode
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="YamlMappingNode"/> class.
    /// </summary>
    /// <param name="tag">The tag of the node; empty when it has none.</param>
    /// <param name="start">Where the node starts.</param>
    /// <param name="end">Where the node ends.</param>
    public YamlMappingNode(string tag, Mark start, Mark end)
        : base(start, end, tag)
    {
    }

    /// <summary>
    ///     Gets the entries, keys with their values, in document order.
    /// </summary>
    public List<KeyValuePair<YamlNode, YamlNode>> Children { get; } = [];
}

/// <summary>
///     Reads the documents of a YAML text into nodes, refusing what the loader cannot read: a syntax error, a
///     document nested too deeply, an alias of an anchor that is not defined, and a repeated key.
/// </summary>
/// <remarks>
///     <para>
///         The reader consumes the events of the parser and never expands an alias: an alias is the node that its
///         anchor named, so a document whose aliases would expand to millions of nodes costs no more than its text.
///         The nesting limit is <see cref="TokenFailure.MaxNestingDepth"/>; the parser fails with a positioned error
///         beyond it. A repeated key is found when its entry is complete, so a syntax error in the value of the entry
///         is reported first. Keys are equal when they have the same tag and the same text, whether they are
///         plain or quoted, or the same structure when they are collections; an alias key is compared as the node that
///         it names. The reader is used by one thread for one text.
///     </para>
///     <para>
///         The parser fails with a <see cref="YamlException"/> that has a position; some failures of the scanner have
///         none, so the reader keeps where the last event ended in <see cref="LastEnd"/> for the caller to use.
///     </para>
/// </remarks>
internal sealed class YamlNodeReader
{
    /// <summary>
    ///     The depth to which two keys that are collections are compared; deeper keys are not equal.
    /// </summary>
    private const int MaxKeyComparisonDepth = 64;

    /// <summary>
    ///     The deepest level at which a node of a configuration may be; the root node is at level 1. The loader of
    ///     YAML that this library used before SharpYaml refused a configuration nested deeper.
    /// </summary>
    private const int MaxDepth = 100;

    /// <summary>
    ///     The depth to which a key that is a collection is written out in a message.
    /// </summary>
    private const int MaxDescribeDepth = 4;

    /// <summary>
    ///     The longest key or alias name, in characters, that a message echoes.
    /// </summary>
    private const int MaxEchoLength = 64;

    /// <summary>
    ///     The anchors of the document that is being read, by name.
    /// </summary>
    private readonly Dictionary<string, YamlNode> _anchors = new(StringComparer.Ordinal);

    /// <summary>
    ///     The collections that are open, innermost last, with the key that waits for its value.
    /// </summary>
    private readonly Stack<OpenCollection> _open = new();

    /// <summary>
    ///     The root nodes of the documents that were read.
    /// </summary>
    private readonly List<YamlNode> _roots = [];

    /// <summary>
    ///     The text that the parser read, to map the marks of its events to the text.
    /// </summary>
    private RelaxedText _relaxed = RelaxedText.None(string.Empty);

    /// <summary>
    ///     Gets where the last event that was read ended.
    /// </summary>
    public Mark LastEnd { get; private set; }

    /// <summary>
    ///     Gets a value that tells whether any event was read.
    /// </summary>
    public bool HasLastEnd { get; private set; }

    /// <summary>
    ///     Reads the documents of a text.
    /// </summary>
    /// <param name="text">The YAML text. Must not be <see langword="null"/>.</param>
    /// <returns>The root node of each document, in order; empty for an empty text or a text of only comments.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="text"/> is <see langword="null"/>.</exception>
    /// <exception cref="YamlException">
    ///     Thrown, with its position, for a syntax error, a document nested deeper than
    ///     <see cref="TokenFailure.MaxNestingDepth"/>, an alias of an anchor that is not defined, and a repeated key.
    /// </exception>
    public List<YamlNode> Read(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var parsed = ParsedEvents.Read(text);
        _relaxed = parsed.Relaxed;
        foreach (var current in parsed.Events)
        {
            LastEnd = _relaxed.ToOriginal(current.End);
            HasLastEnd = true;
            Add(current);
        }

        switch (parsed.Failure)
        {
            case null:
                return _roots;
            case YamlException exception:
                // The marks of the failure are those of the text that the parser read
                throw new YamlException(
                    _relaxed.ToOriginal(exception.Start),
                    _relaxed.ToOriginal(exception.End),
                    string.IsNullOrEmpty(exception.Reason) ? exception.Message : exception.Reason);
            default:
                ExceptionDispatchInfo.Capture(parsed.Failure).Throw();
                return _roots;
        }
    }

    /// <summary>
    ///     Takes the next event of the parser.
    /// </summary>
    /// <param name="parsingEvent">The event.</param>
    private void Add(ParsingEvent parsingEvent)
    {
        switch (parsingEvent)
        {
            case DocumentStart:
                // Anchors do not cross documents
                _anchors.Clear();
                break;
            case Scalar scalar:
                CheckDepth(scalar);
                Attach(
                    new YamlScalarNode(scalar.Value, scalar.Style, TagOf(scalar), StartOf(scalar), _relaxed.ToOriginal(scalar.End)),
                    scalar);
                break;
            case SequenceStart sequence:
                CheckDepth(sequence);
                _open.Push(new OpenCollection(Register(
                    new YamlSequenceNode(TagOf(sequence), _relaxed.ToOriginal(sequence.Start), _relaxed.ToOriginal(sequence.End)), sequence)));
                break;
            case MappingStart mapping:
                CheckDepth(mapping);
                _open.Push(new OpenCollection(Register(
                    new YamlMappingNode(TagOf(mapping), _relaxed.ToOriginal(mapping.Start), _relaxed.ToOriginal(mapping.End)), mapping)));
                break;
            case SequenceEnd or MappingEnd:
                // A collection is complete: it goes into the collection that holds it, or is the root of a document
                Attach(_open.Pop().Node, null);
                break;
            case AnchorAlias alias:
                // An alias is the node of its anchor; the anchor has to be defined earlier in the same document. The readers
                // before SharpYaml gave neither of these errors a position, so they are reported at the start of the text
                if (_open.Count == 0)
                {
                    throw new YamlException(default, default, "A document cannot contain only an alias");
                }

                if (!_anchors.TryGetValue(alias.Value, out var target))
                {
                    throw new YamlException(default, default, $"The anchor '{Shorten(alias.Value)}' does not exists");
                }

                Attach(target, null);
                break;
            default:
                break;
        }
    }

    /// <summary>
    ///     Gets the tag of a node event.
    /// </summary>
    /// <param name="node">The event.</param>
    /// <returns>The tag, empty when the node has none.</returns>
    private static string TagOf(NodeEvent node) => string.IsNullOrEmpty(node.Tag) ? string.Empty : node.Tag;

    /// <summary>
    ///     Gets the position where a scalar starts, as the readers before SharpYaml gave it for the empty node of an empty
    ///     document.
    /// </summary>
    /// <remarks>
    ///     SharpYaml puts the empty node of an empty document where the next token starts; the readers before it put the
    ///     node where that token ends, which is one column on for the end of the text and three columns on for a document
    ///     marker. A configuration with a second document that is empty is reported there.
    /// </remarks>
    /// <param name="scalar">The scalar event.</param>
    /// <returns>The mark of the start of the node in the text.</returns>
    private Mark StartOf(Scalar scalar)
    {
        var start = _relaxed.ToOriginal(scalar.Start);
        if (_open.Count > 0 || scalar.Value.Length != 0 || scalar.Style != ScalarStyle.Plain
            || scalar.Start.Index != scalar.End.Index || !string.IsNullOrEmpty(scalar.Anchor) || !string.IsNullOrEmpty(scalar.Tag))
        {
            return start;
        }

        var text = _relaxed.Text;
        var index = scalar.Start.Index;
        var columns = 0;
        if (index >= text.Length)
        {
            columns = 1;
        }
        else if (index + 3 <= text.Length && (string.CompareOrdinal(text, index, "---", 0, 3) == 0 || string.CompareOrdinal(text, index, "...", 0, 3) == 0))
        {
            columns = 3;
        }

        return new Mark(start.Index, start.Line, start.Column + columns);
    }

    /// <summary>
    ///     Refuses a node that would be nested deeper than <see cref="MaxDepth"/> levels, which a configuration is not.
    /// </summary>
    /// <param name="node">The event of the node that starts.</param>
    /// <exception cref="YamlException">Thrown, at the node, when it is at a level deeper than the limit.</exception>
    private void CheckDepth(NodeEvent node)
    {
        // The root node is at level 1; the nodes of the collections that are open are above this one
        if (_open.Count + 1 > MaxDepth)
        {
            // The reader before SharpYaml reported the end of a scalar, and the start of a collection
            var at = node is Scalar ? _relaxed.ToOriginal(node.End) : _relaxed.ToOriginal(node.Start);
            throw new YamlException(at, at, "The maximum depth has been exceeded.");
        }
    }

    /// <summary>
    ///     Records the anchor of a node that is not complete yet.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <param name="source">The event of the node.</param>
    /// <returns>The node.</returns>
    private YamlNode Register(YamlNode node, NodeEvent source)
    {
        if (!string.IsNullOrEmpty(source.Anchor))
        {
            _anchors[source.Anchor] = node;
        }

        return node;
    }

    /// <summary>
    ///     Puts a complete node into the collection that holds it, or makes it the root of a document.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <param name="source">The event of a scalar, which names its anchor; <see langword="null"/> for a collection or an alias.</param>
    private void Attach(YamlNode node, NodeEvent? source)
    {
        if (source is not null)
        {
            Register(node, source);
        }

        if (_open.Count == 0)
        {
            _roots.Add(node);
            return;
        }

        var parent = _open.Peek();
        switch (parent.Node)
        {
            case YamlSequenceNode sequence:
                sequence.Children.Add(node);
                break;
            case YamlMappingNode when parent.PendingKey is null:
                parent.PendingKey = node;
                break;
            case YamlMappingNode mapping:
                AddEntry(parent, mapping, parent.PendingKey, node);
                parent.PendingKey = null;
                break;
        }
    }

    /// <summary>
    ///     Adds an entry to a mapping, refusing a key that the mapping already has.
    /// </summary>
    /// <param name="open">The mapping, with the scalar keys that it has so far.</param>
    /// <param name="mapping">The mapping.</param>
    /// <param name="key">The key.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="YamlException">Thrown, at the key, when the mapping has the key already.</exception>
    private static void AddEntry(OpenCollection open, YamlMappingNode mapping, YamlNode key, YamlNode value)
    {
        // A scalar key is looked up by its tag and text; only a key that is a collection is compared one by one
        var repeated = key is YamlScalarNode scalarKey
            ? !open.ScalarKeys.Add((scalarKey.Tag, scalarKey.Value))
            : mapping.Children.Any(entry => entry.Key is not YamlScalarNode && SameNode(entry.Key, key, 0));
        if (repeated)
        {
            throw new YamlException(key.Start, key.End, $"Duplicate key {Shorten(Describe(key, 0))}");
        }

        mapping.Children.Add(new KeyValuePair<YamlNode, YamlNode>(key, value));
    }

    /// <summary>
    ///     Writes a key for a message: the text of a scalar, and a collection in flow style.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <param name="depth">How deep the description already is; deeper nodes are not written out.</param>
    /// <returns>The text, such as <c>name</c> or <c>[ a, b ]</c>.</returns>
    private static string Describe(YamlNode node, int depth) => node switch
    {
        YamlScalarNode scalar => scalar.Value,
        _ when depth >= MaxDescribeDepth => "...",
        YamlSequenceNode sequence => $"[ {string.Join(", ", sequence.Children.Select(item => Describe(item, depth + 1)))} ]",
        YamlMappingNode mapping =>
            $"{{ {string.Join(", ", mapping.Children.Select(entry => $"{Describe(entry.Key, depth + 1)}: {Describe(entry.Value, depth + 1)}"))} }}",
        _ => string.Empty
    };

    /// <summary>
    ///     Determines whether two nodes are equal as keys: the same tag and the same text for scalars, whatever
    ///     their style, and the same structure for collections.
    /// </summary>
    /// <param name="first">The first node.</param>
    /// <param name="second">The second node.</param>
    /// <param name="depth">How deep the comparison already is.</param>
    /// <returns><see langword="true"/> when the nodes are equal.</returns>
    private static bool SameNode(YamlNode first, YamlNode second, int depth)
    {
        if (ReferenceEquals(first, second))
        {
            return true;
        }

        if (depth > MaxKeyComparisonDepth || first.GetType() != second.GetType()
            || !string.Equals(first.Tag, second.Tag, StringComparison.Ordinal))
        {
            return false;
        }

        switch (first)
        {
            case YamlScalarNode scalar:
                return string.Equals(scalar.Value, ((YamlScalarNode)second).Value, StringComparison.Ordinal);
            case YamlSequenceNode sequence:
                var other = ((YamlSequenceNode)second).Children;
                return sequence.Children.Count == other.Count
                    && sequence.Children.Zip(other).All(pair => SameNode(pair.First, pair.Second, depth + 1));
            case YamlMappingNode mapping:
                var entries = ((YamlMappingNode)second).Children;
                return mapping.Children.Count == entries.Count
                    && mapping.Children.Zip(entries).All(pair =>
                        SameNode(pair.First.Key, pair.Second.Key, depth + 1)
                        && SameNode(pair.First.Value, pair.Second.Value, depth + 1));
            default:
                return false;
        }
    }

    /// <summary>
    ///     Cuts a text that a message echoes to <see cref="MaxEchoLength"/> characters.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The text, or its first characters followed by <c>...</c> when it is longer than the cap.</returns>
    private static string Shorten(string text) =>
        text.Length > MaxEchoLength ? text[..MaxEchoLength] + "..." : text;

    /// <summary>
    ///     A collection that is open, with the key of its next entry when a mapping has read the key and waits for
    ///     the value.
    /// </summary>
    private sealed class OpenCollection
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="OpenCollection"/> class.
        /// </summary>
        /// <param name="node">The collection.</param>
        public OpenCollection(YamlNode node) => Node = node;

        /// <summary>
        ///     Gets the collection.
        /// </summary>
        public YamlNode Node { get; }

        /// <summary>
        ///     Gets or sets the key that waits for its value.
        /// </summary>
        public YamlNode? PendingKey { get; set; }

        /// <summary>
        ///     Gets the tag and text of the scalar keys that a mapping has so far.
        /// </summary>
        public HashSet<(string Tag, string Value)> ScalarKeys { get; } = [];
    }
}
