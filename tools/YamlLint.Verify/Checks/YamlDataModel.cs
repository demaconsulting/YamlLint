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
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;
using SharpYaml;
using SharpYaml.Events;

namespace DemaConsulting.YamlLint.Verify.Checks;

/// <summary>
///     The outcome of loading a text into the canonical data model.
/// </summary>
/// <param name="Loaded">Whether the text is valid YAML.</param>
/// <param name="Canonical">The canonical form of all documents, or <see langword="null"/> when the text is not valid.</param>
/// <param name="Error">The reason the text is not valid, or <see langword="null"/>.</param>
internal sealed record ModelLoad(bool Loaded, string? Canonical, string? Error);

/// <summary>
///     Builds a canonical form of the data that a YAML text loads to, from the SharpYaml parser events.
/// </summary>
/// <remarks>
///     <para>
///         This is the first, in-process half of the data check of fix-check. It does not use the scanner and
///         token view that the library's rules and fixer are built on: it reads the events of the SharpYaml
///         parser and resolves plain scalars the way YAML 1.1 loaders (PyYAML, and so yamllint) do: booleans such
///         as <c>yes</c> and <c>on</c>, integers in binary, octal, hex and sexagesimal form, floats, null and
///         timestamps. Explicit tags are kept (a custom tag such as <c>!Ref</c> becomes part of the value).
///     </para>
///     <para>
///         The canonical form ignores everything that does not change the loaded data: the scalar style, comments,
///         the order of the keys of a mapping, anchor names (an alias is replaced by what it refers to) and the
///         spelling of a number or boolean. A duplicate key keeps the last value, as the loaders do. Strings are
///         length-prefixed, so the form needs no escaping. Pure and thread-safe.
///     </para>
/// </remarks>
internal static partial class YamlDataModel
{
    /// <summary>
    ///     The deepest nesting that is canonicalized.
    /// </summary>
    private const int MaxDepth = 1500;

    /// <summary>
    ///     The deepest nesting that the parser reads; deeper text is not loaded.
    /// </summary>
    private const int MaxParserDepth = MaxDepth;

    /// <summary>
    ///     The prefix of the tags that the YAML specification defines.
    /// </summary>
    private const string YamlTagPrefix = "tag:yaml.org,2002:";

    /// <summary>
    ///     Loads a text.
    /// </summary>
    /// <param name="text">The YAML text. Must not be null.</param>
    /// <param name="yaml12">Whether plain scalars are resolved with the core schema of YAML 1.2 instead of YAML 1.1.</param>
    /// <returns>The canonical form, or the reason the text is not valid YAML.</returns>
    public static ModelLoad Load(string text, bool yaml12 = false)
    {
        ArgumentNullException.ThrowIfNull(text);
        try
        {
            var documents = new List<string>();
            foreach (var root in ReadDocuments(text, yaml12))
            {
                documents.Add(Canonicalize(root, [], 0));
            }

            return new ModelLoad(true, string.Join("|", documents), null);
        }
        catch (Exception ex) when (ex is YamlException or InvalidOperationException or FormatException or ArgumentException)
        {
            return new ModelLoad(false, null, ex.Message);
        }
    }

    /// <summary>
    ///     Resolves a plain, untagged scalar to its canonical form, as a YAML 1.1 loader does.
    /// </summary>
    /// <param name="value">The text of the scalar. Must not be null.</param>
    /// <returns>The canonical form.</returns>
    public static string ResolvePlain(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (BoolPattern().IsMatch(value))
        {
            return Bool(value);
        }

        if (FloatPattern().IsMatch(value))
        {
            return Float(value);
        }

        if (IntPattern().IsMatch(value))
        {
            return Int(value);
        }

        return value switch
        {
            "<<" => "m",
            "" or "~" or "null" or "Null" or "NULL" => "n",
            _ when TimestampPattern().IsMatch(value) => $"t{value.Length}:{value}",
            _ => Str(value)
        };
    }

    /// <summary>
    ///     Resolves a plain, untagged scalar to its canonical form, as a loader of the core schema of YAML 1.2 does:
    ///     only <c>true</c> and <c>false</c> are booleans, an integer is decimal, <c>0o</c> octal or <c>0x</c> hex,
    ///     a number has no underscores and no sexagesimal form, and there are no timestamps.
    /// </summary>
    /// <param name="value">The text of the scalar. Must not be null.</param>
    /// <returns>The canonical form.</returns>
    public static string ResolvePlainYaml12(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (Bool12Pattern().IsMatch(value))
        {
            return Bool(value);
        }

        if (Int12Pattern().IsMatch(value))
        {
            return Int12(value);
        }

        if (Float12Pattern().IsMatch(value))
        {
            return Float(value);
        }

        return value switch
        {
            "<<" => "m",
            "" or "~" or "null" or "Null" or "NULL" => "n",
            _ => Str(value)
        };
    }

    /// <summary>
    ///     Reads the documents of a text into node trees.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="yaml12">Whether plain scalars are resolved as YAML 1.2.</param>
    /// <returns>The root node of every document.</returns>
    private static IEnumerable<Node> ReadDocuments(string text, bool yaml12)
    {
        using var reader = new StringReader(text);
        var parser = Parser.CreateParser(reader, MaxParserDepth);
        var anchors = new Dictionary<string, Node>(StringComparer.Ordinal);
        var open = new Stack<Node>();
        Node? root = null;
        while (parser.MoveNext())
        {
            switch (parser.Current)
            {
                case DocumentStart:
                    anchors.Clear();
                    open.Clear();
                    root = null;
                    break;
                case DocumentEnd:
                    yield return root ?? new Node(NodeKind.Scalar, null, string.Empty, ScalarStyle.Plain);
                    root = null;
                    break;
                case SequenceEnd or MappingEnd:
                    open.Pop();
                    break;
                case Scalar scalar:
                    Attach(new Node(NodeKind.Scalar, TagOf(scalar.Tag), scalar.Value, scalar.Style) { Yaml12 = yaml12 }, scalar.Anchor, anchors, open, ref root);
                    break;
                case SequenceStart sequence:
                    Attach(new Node(NodeKind.Sequence, TagOf(sequence.Tag), null, ScalarStyle.Any), sequence.Anchor, anchors, open, ref root);
                    break;
                case MappingStart mapping:
                    Attach(new Node(NodeKind.Mapping, TagOf(mapping.Tag), null, ScalarStyle.Any), mapping.Anchor, anchors, open, ref root);
                    break;
                case AnchorAlias alias:
                    if (!anchors.TryGetValue(alias.Value, out var target))
                    {
                        throw new InvalidOperationException($"The alias '{alias.Value}' has no anchor.");
                    }

                    Attach(new Node(NodeKind.Alias, null, null, ScalarStyle.Any) { Target = target }, null, anchors, open, ref root);
                    break;
                default:
                    break;
            }
        }
    }

    /// <summary>
    ///     Gets the tag of an event as text.
    /// </summary>
    /// <param name="tag">The tag of the event.</param>
    /// <returns>The tag, or <see langword="null"/> when there is none.</returns>
    private static string? TagOf(string? tag) => string.IsNullOrEmpty(tag) ? null : tag;

    /// <summary>
    ///     Attaches a new node to the open container (or makes it the root), registers its anchor and opens it when it is a container.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <param name="anchor">The anchor of the node, or empty.</param>
    /// <param name="anchors">The anchors of the document.</param>
    /// <param name="open">The containers that are open.</param>
    /// <param name="root">The root of the document.</param>
    private static void Attach(Node node, string? anchor, Dictionary<string, Node> anchors, Stack<Node> open, ref Node? root)
    {
        if (open.Count == 0)
        {
            root = node;
        }
        else
        {
            open.Peek().Children.Add(node);
        }

        if (!string.IsNullOrEmpty(anchor))
        {
            anchors[anchor] = node;
        }

        if (node.Kind is NodeKind.Sequence or NodeKind.Mapping)
        {
            open.Push(node);
        }
    }
    /// <summary>
    ///     Creates the canonical form of a node.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <param name="inProgress">The containers that are being canonicalized, to find a cycle.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <returns>The canonical form.</returns>
    private static string Canonicalize(Node node, HashSet<Node> inProgress, int depth)
    {
        if (depth > MaxDepth)
        {
            throw new InvalidOperationException("The document is nested too deeply to compare.");
        }

        switch (node.Kind)
        {
            case NodeKind.Alias:
                var target = node.Target!;
                return inProgress.Contains(target) ? "cycle" : CanonicalizeCached(target, inProgress, depth);
            case NodeKind.Scalar:
                return ScalarForm(node);
            default:
                return CanonicalizeCached(node, inProgress, depth);
        }
    }

    /// <summary>
    ///     Creates the canonical form of a node once; aliases reuse it.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <param name="inProgress">The containers that are being canonicalized.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <returns>The canonical form.</returns>
    private static string CanonicalizeCached(Node node, HashSet<Node> inProgress, int depth)
    {
        if (node.Kind == NodeKind.Scalar)
        {
            return ScalarForm(node);
        }

        if (node.Cached is not null)
        {
            return node.Cached;
        }

        inProgress.Add(node);
        try
        {
            string form;
            if (node.Kind == NodeKind.Sequence)
            {
                form = "[" + string.Join(",", node.Children.Select(child => Canonicalize(child, inProgress, depth + 1))) + "]";
            }
            else
            {
                // The last value of a duplicate key wins; the order of the keys does not matter
                var pairs = new Dictionary<string, string>(StringComparer.Ordinal);
                for (var i = 0; i + 1 < node.Children.Count; i += 2)
                {
                    pairs[Canonicalize(node.Children[i], inProgress, depth + 1)] = Canonicalize(node.Children[i + 1], inProgress, depth + 1);
                }

                form = "{" + string.Join(";", pairs.OrderBy(static p => p.Key, StringComparer.Ordinal).Select(static p => $"{p.Key}={p.Value}")) + "}";
            }

            node.Cached = TagForm(node.Tag, form);
            return node.Cached;
        }
        finally
        {
            inProgress.Remove(node);
        }
    }

    /// <summary>
    ///     Adds the explicit tag of a collection to its canonical form.
    /// </summary>
    /// <param name="tag">The tag, or <see langword="null"/>.</param>
    /// <param name="form">The canonical form of the collection.</param>
    /// <returns>The form, with the tag in front when it is a tag that changes the meaning.</returns>
    private static string TagForm(string? tag, string form) =>
        tag is null or "!" or "tag:yaml.org,2002:seq" or "tag:yaml.org,2002:map" ? form : $"<{tag}>{form}";

    /// <summary>
    ///     Resolves a scalar node: by its tag, or, when it is plain and untagged, by YAML 1.1 rules.
    /// </summary>
    /// <param name="node">The scalar node.</param>
    /// <returns>The canonical form.</returns>
    private static string ScalarForm(Node node)
    {
        var value = node.Text ?? string.Empty;
        if (node.Tag is null)
        {
            return node.Style == ScalarStyle.Plain ? ResolvePlainFor(node.Yaml12, value) : Str(value);
        }

        if (node.Tag == "!")
        {
            return Str(value);
        }

        if (!node.Tag.StartsWith(YamlTagPrefix, StringComparison.Ordinal))
        {
            return $"<{node.Tag}>{Str(value)}";
        }

        // An explicit tag of the YAML schema: the value is converted the way the tag says
        return TaggedForm(node.Tag[YamlTagPrefix.Length..], value, node.Yaml12);
    }

    /// <summary>
    ///     Resolves a plain scalar under YAML 1.1 or YAML 1.2.
    /// </summary>
    /// <param name="yaml12">Whether to use the core schema of YAML 1.2.</param>
    /// <param name="value">The text.</param>
    /// <returns>The canonical form.</returns>
    private static string ResolvePlainFor(bool yaml12, string value) =>
        yaml12 ? ResolvePlainYaml12(value) : ResolvePlain(value);

    /// <summary>
    ///     Converts the value of a scalar with an explicit tag of the YAML schema.
    /// </summary>
    /// <param name="type">The name of the tag without its prefix, such as <c>int</c>.</param>
    /// <param name="value">The text.</param>
    /// <param name="yaml12">Whether to use the core schema of YAML 1.2.</param>
    /// <returns>The canonical form: the converted value, or the text when it does not fit the tag.</returns>
    private static string TaggedForm(string type, string value, bool yaml12) => type switch
    {
        "str" => Str(value),
        "null" => "n",
        "bool" => BoolIsTyped(value, yaml12) ? Bool(value) : Str(value),
        "int" => IntIsTyped(value, yaml12) ? IntOf(value, yaml12) : Str(value),
        "float" => FloatIsTyped(value, yaml12) ? Float(value) : Str(value),
        "timestamp" => $"t{value.Length}:{value}",
        var other => $"<{YamlTagPrefix}{other}>{Str(value)}"
    };

    /// <summary>
    ///     Determines whether a text is a boolean under YAML 1.1 or YAML 1.2.
    /// </summary>
    /// <param name="value">The text.</param>
    /// <param name="yaml12">Whether to use the core schema of YAML 1.2.</param>
    /// <returns><see langword="true"/> when the text is a boolean spelling of the schema.</returns>
    private static bool BoolIsTyped(string value, bool yaml12) =>
        yaml12 ? Bool12Pattern().IsMatch(value) : BoolPattern().IsMatch(value);

    /// <summary>
    ///     Determines whether a text is an integer under YAML 1.1 or YAML 1.2.
    /// </summary>
    /// <param name="value">The text.</param>
    /// <param name="yaml12">Whether to use the core schema of YAML 1.2.</param>
    /// <returns><see langword="true"/> when the text is an integer spelling of the schema.</returns>
    private static bool IntIsTyped(string value, bool yaml12) =>
        yaml12 ? Int12Pattern().IsMatch(value) : IntPattern().IsMatch(value);

    /// <summary>
    ///     Determines whether a text is a float under YAML 1.1 or YAML 1.2.
    /// </summary>
    /// <param name="value">The text.</param>
    /// <param name="yaml12">Whether to use the core schema of YAML 1.2.</param>
    /// <returns><see langword="true"/> when the text is a float spelling of the schema.</returns>
    private static bool FloatIsTyped(string value, bool yaml12) =>
        yaml12 ? Float12Pattern().IsMatch(value) : FloatPattern().IsMatch(value);

    /// <summary>
    ///     Formats an integer under YAML 1.1 or YAML 1.2.
    /// </summary>
    /// <param name="value">The text, which matches the integer pattern of the schema.</param>
    /// <param name="yaml12">Whether to use the core schema of YAML 1.2.</param>
    /// <returns>The canonical form.</returns>
    private static string IntOf(string value, bool yaml12) => yaml12 ? Int12(value) : Int(value);

    /// <summary>
    ///     Formats an integer of the YAML 1.2 core schema.
    /// </summary>
    /// <param name="value">The text, which matches the YAML 1.2 integer pattern.</param>
    /// <returns>The canonical form, the same as <see cref="Int"/> gives for the same number.</returns>
    private static string Int12(string value)
    {
        if (value.StartsWith("0x", StringComparison.Ordinal))
        {
            return "i:" + BigInteger.Parse("0" + value[2..], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
        }

        if (value.StartsWith("0o", StringComparison.Ordinal))
        {
            return "i:" + value[2..].Aggregate(BigInteger.Zero, static (sum, digit) => (sum * 8) + (digit - '0')).ToString(CultureInfo.InvariantCulture);
        }

        return "i:" + BigInteger.Parse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    ///     Formats a string.
    /// </summary>
    /// <param name="value">The string.</param>
    /// <returns>The length-prefixed form.</returns>
    private static string Str(string value) => $"s{value.Length}:{value}";

    /// <summary>
    ///     Formats a boolean of YAML 1.1.
    /// </summary>
    /// <param name="value">The text, one of the YAML 1.1 boolean words.</param>
    /// <returns>The canonical form.</returns>
    private static string Bool(string value) =>
        value.ToLowerInvariant() is "yes" or "true" or "on" ? "b:true" : "b:false";

    /// <summary>
    ///     Formats an integer of YAML 1.1.
    /// </summary>
    /// <param name="value">The text, which matches the integer pattern.</param>
    /// <returns>The canonical form.</returns>
    private static string Int(string value)
    {
        var text = value.Replace("_", string.Empty, StringComparison.Ordinal);
        var negative = text.StartsWith('-');
        if (text.StartsWith('-') || text.StartsWith('+'))
        {
            text = text[1..];
        }

        BigInteger number;
        if (text.Contains(':', StringComparison.Ordinal))
        {
            number = text.Split(':').Aggregate(BigInteger.Zero, static (sum, part) => (sum * 60) + BigInteger.Parse(part, CultureInfo.InvariantCulture));
        }
        else if (text.StartsWith("0b", StringComparison.Ordinal))
        {
            number = text[2..].Aggregate(BigInteger.Zero, static (sum, digit) => (sum * 2) + (digit - '0'));
        }
        else if (text.StartsWith("0x", StringComparison.Ordinal))
        {
            number = BigInteger.Parse("0" + text[2..], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
        }
        else if (text.Length > 1 && text[0] == '0')
        {
            number = text[1..].Aggregate(BigInteger.Zero, static (sum, digit) => (sum * 8) + (digit - '0'));
        }
        else
        {
            number = BigInteger.Parse(text, CultureInfo.InvariantCulture);
        }

        return "i:" + (negative ? -number : number).ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    ///     Formats a float of YAML 1.1.
    /// </summary>
    /// <param name="value">The text, which matches the float pattern.</param>
    /// <returns>The canonical form.</returns>
    private static string Float(string value)
    {
        var text = value.Replace("_", string.Empty, StringComparison.Ordinal).ToLowerInvariant();
        var negative = text.StartsWith('-');
        if (text.StartsWith('-') || text.StartsWith('+'))
        {
            text = text[1..];
        }

        double number;
        if (text == ".inf")
        {
            number = double.PositiveInfinity;
        }
        else if (text == ".nan")
        {
            return "f:nan";
        }
        else if (text.Contains(':', StringComparison.Ordinal))
        {
            number = text.Split(':').Aggregate(0.0, static (sum, part) => (sum * 60) + double.Parse(part, CultureInfo.InvariantCulture));
        }
        else
        {
            number = double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        return "f:" + (negative ? -number : number).ToString("R", CultureInfo.InvariantCulture);
    }

    /// <summary>
    ///     The words that YAML 1.1 loads as booleans.
    /// </summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(@"^(?:yes|Yes|YES|no|No|NO|true|True|TRUE|false|False|FALSE|on|On|ON|off|Off|OFF)$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 5000)]
    private static partial Regex BoolPattern();

    /// <summary>
    ///     The integers of YAML 1.1: binary, octal, decimal, hex and sexagesimal.
    /// </summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(@"^(?:[-+]?0b[0-1_]+|[-+]?0[0-7_]+|[-+]?(?:0|[1-9][0-9_]*)|[-+]?0x[0-9a-fA-F_]+|[-+]?[1-9][0-9_]*(?::[0-5]?[0-9])+)$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 5000)]
    private static partial Regex IntPattern();

    /// <summary>
    ///     The floats of YAML 1.1, including infinity, not a number and sexagesimal.
    /// </summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(@"^(?:[-+]?(?:[0-9][0-9_]*)\.[0-9_]*(?:[eE][-+][0-9]+)?|\.[0-9][0-9_]*(?:[eE][-+][0-9]+)?|[-+]?[0-9][0-9_]*(?::[0-5]?[0-9])+\.[0-9_]*|[-+]?\.(?:inf|Inf|INF)|\.(?:nan|NaN|NAN))$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 5000)]
    private static partial Regex FloatPattern();

    /// <summary>
    ///     The timestamps of YAML 1.1.
    /// </summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(@"^(?:[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]|[0-9][0-9][0-9][0-9]-[0-9][0-9]?-[0-9][0-9]?(?:[Tt]|[ \t]+)[0-9][0-9]?:[0-9][0-9]:[0-9][0-9](?:\.[0-9]*)?(?:[ \t]*(?:Z|[-+][0-9][0-9]?(?::[0-9][0-9])?))?)$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 5000)]
    private static partial Regex TimestampPattern();

    /// <summary>
    ///     The words that the YAML 1.2 core schema loads as booleans.
    /// </summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(@"^(?:true|True|TRUE|false|False|FALSE)$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 5000)]
    private static partial Regex Bool12Pattern();

    /// <summary>
    ///     The integers of the YAML 1.2 core schema: decimal, octal with 0o, and hex.
    /// </summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(@"^(?:[-+]?[0-9]+|0o[0-7]+|0x[0-9a-fA-F]+)$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 5000)]
    private static partial Regex Int12Pattern();

    /// <summary>
    ///     The floats of the YAML 1.2 core schema, including infinity and not a number.
    /// </summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(@"^(?:[-+]?(?:\.[0-9]+|[0-9]+(?:\.[0-9]*)?)(?:[eE][-+]?[0-9]+)?|[-+]?\.(?:inf|Inf|INF)|\.(?:nan|NaN|NAN))$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 5000)]
    private static partial Regex Float12Pattern();

    /// <summary>
    ///     What kind of node a <see cref="Node"/> is.
    /// </summary>
    private enum NodeKind
    {
        /// <summary>A scalar.</summary>
        Scalar,

        /// <summary>A sequence.</summary>
        Sequence,

        /// <summary>A mapping; its children alternate key and value.</summary>
        Mapping,

        /// <summary>An alias of another node.</summary>
        Alias
    }

    /// <summary>
    ///     A node of the tree that the events build.
    /// </summary>
    private sealed class Node
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="Node"/> class.
        /// </summary>
        /// <param name="kind">The kind.</param>
        /// <param name="tag">The explicit tag, or <see langword="null"/>.</param>
        /// <param name="text">The text of a scalar.</param>
        /// <param name="style">The style of a scalar.</param>
        public Node(NodeKind kind, string? tag, string? text, ScalarStyle style)
        {
            Kind = kind;
            Tag = tag;
            Text = text;
            Style = style;
        }

        /// <summary>Gets the kind.</summary>
        public NodeKind Kind { get; }

        /// <summary>Gets the explicit tag.</summary>
        public string? Tag { get; }

        /// <summary>Gets the text of a scalar.</summary>
        public string? Text { get; }

        /// <summary>Gets the style of a scalar.</summary>
        public ScalarStyle Style { get; }

        /// <summary>Gets the children of a collection.</summary>
        public List<Node> Children { get; } = [];

        /// <summary>Gets or sets the node an alias refers to.</summary>
        public Node? Target { get; set; }

        /// <summary>Gets or sets a value indicating whether a plain scalar is resolved as YAML 1.2 instead of YAML 1.1.</summary>
        public bool Yaml12 { get; init; }

        /// <summary>Gets or sets the canonical form once it is known.</summary>
        public string? Cached { get; set; }
    }
}
