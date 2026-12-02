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

using System.Text.Json;
using System.Text.RegularExpressions;
using DemaConsulting.YamlLint.Verify.Cli;

namespace DemaConsulting.YamlLint.Verify.Verification;

/// <summary>
///     One known intended difference: the findings it covers and the reason it is intended.
/// </summary>
/// <remarks>
///     Every field except <see cref="Reason"/> narrows the entry; a finding is covered when it satisfies all the
///     fields that are given. The glob and the usage count are state of the entry, the rest is immutable.
/// </remarks>
internal sealed class SuppressionEntry
{
    /// <summary>
    ///     The compiled path glob, or <see langword="null"/> for any path.
    /// </summary>
    private readonly Regex? _path;

    /// <summary>
    ///     How often the entry covered a finding.
    /// </summary>
    private int _uses;

    /// <summary>
    ///     Initializes a new instance of the <see cref="SuppressionEntry"/> class.
    /// </summary>
    /// <param name="kind">The kind of finding, or <see langword="null"/> for any failure kind.</param>
    /// <param name="rule">The rule, or <see langword="null"/> for any rule.</param>
    /// <param name="config">The configuration name, or <see langword="null"/> for any.</param>
    /// <param name="pathGlob">The glob that the display path must match, or <see langword="null"/> for any path.</param>
    /// <param name="line">The line, or <see langword="null"/> for any line.</param>
    /// <param name="contains">Text that the detail must contain, or <see langword="null"/> for any detail.</param>
    /// <param name="reason">Why the difference is intended. Must not be blank.</param>
    public SuppressionEntry(FindingKind? kind, string? rule, string? config, string? pathGlob, int? line, string? contains, string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        Kind = kind;
        Rule = rule;
        Config = config;
        PathGlob = pathGlob;
        Line = line;
        Contains = contains;
        Reason = reason;
        _path = pathGlob is null ? null : GlobMatcher.ToRegex(pathGlob);
    }

    /// <summary>
    ///     Gets the kind of finding that the entry covers, or <see langword="null"/> for any failure kind.
    /// </summary>
    public FindingKind? Kind { get; }

    /// <summary>
    ///     Gets the rule that the entry covers, or <see langword="null"/> for any.
    /// </summary>
    public string? Rule { get; }

    /// <summary>
    ///     Gets the configuration that the entry covers, or <see langword="null"/> for any.
    /// </summary>
    public string? Config { get; }

    /// <summary>
    ///     Gets the path glob, or <see langword="null"/> for any path.
    /// </summary>
    public string? PathGlob { get; }

    /// <summary>
    ///     Gets the line that the entry covers, or <see langword="null"/> for any.
    /// </summary>
    public int? Line { get; }

    /// <summary>
    ///     Gets the text that the detail must contain, or <see langword="null"/> for any.
    /// </summary>
    public string? Contains { get; }

    /// <summary>
    ///     Gets the reason that the difference is intended.
    /// </summary>
    public string Reason { get; }

    /// <summary>
    ///     Gets the number of findings that the entry covered.
    /// </summary>
    public int Uses => Volatile.Read(ref _uses);

    /// <summary>
    ///     Determines whether the entry covers a finding, and counts the use when it does.
    /// </summary>
    /// <param name="finding">The finding. Must not be null.</param>
    /// <param name="displayPath">The display path of its file. Must not be null.</param>
    /// <returns><see langword="true"/> when the finding is a failure that satisfies every given field.</returns>
    public bool Covers(Finding finding, string displayPath)
    {
        ArgumentNullException.ThrowIfNull(finding);
        ArgumentNullException.ThrowIfNull(displayPath);
        if (!finding.Kind.IsFailure()
            || (Kind is { } kind && kind != finding.Kind)
            || (Rule is not null && !string.Equals(Rule, finding.Rule, StringComparison.Ordinal))
            || (Config is not null && !string.Equals(Config, finding.Config, StringComparison.OrdinalIgnoreCase))
            || (Line is { } line && line != finding.Line)
            || (Contains is not null && !finding.Detail.Contains(Contains, StringComparison.Ordinal))
            || (_path is not null && !_path.IsMatch(displayPath)))
        {
            return false;
        }

        Interlocked.Increment(ref _uses);
        return true;
    }
}

/// <summary>
///     The known intended differences, read from the suppression file.
/// </summary>
/// <remarks>
///     <para>
///         The file is JSON: <c>{ "suppressions": [ { "kind": "ours-only", "rule": "comments", "config": "default",
///         "path": "**/in.yaml", "line": 3, "contains": "text", "reason": "why" } ] }</c>. Only <c>reason</c> is
///         required. Comments and trailing commas are allowed.
///     </para>
///     <para>
///         <see cref="Apply"/> is thread-safe. An entry that covered nothing in a run is reported as unused so that
///         stale entries are noticed.
///     </para>
/// </remarks>
internal sealed class SuppressionSet
{
    /// <summary>
    ///     The set without entries.
    /// </summary>
    public static readonly SuppressionSet Empty = new([]);

    /// <summary>
    ///     The entries, in file order.
    /// </summary>
    private readonly IReadOnlyList<SuppressionEntry> _entries;

    /// <summary>
    ///     Initializes a new instance of the <see cref="SuppressionSet"/> class.
    /// </summary>
    /// <param name="entries">The entries. Must not be null.</param>
    public SuppressionSet(IReadOnlyList<SuppressionEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        _entries = entries;
    }

    /// <summary>
    ///     Gets a value indicating whether the set has no entries.
    /// </summary>
    public bool IsEmpty => _entries.Count == 0;

    /// <summary>
    ///     Gets the entries.
    /// </summary>
    public IReadOnlyList<SuppressionEntry> Entries => _entries;

    /// <summary>
    ///     Gets the entries that covered nothing so far.
    /// </summary>
    public IReadOnlyList<SuppressionEntry> Unused => [.. _entries.Where(static e => e.Uses == 0)];

    /// <summary>
    ///     Reads a suppression file.
    /// </summary>
    /// <param name="path">The path of the file. Must not be null.</param>
    /// <returns>The set.</returns>
    /// <exception cref="UsageException">Thrown when the file cannot be read or is invalid.</exception>
    public static SuppressionSet Load(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        try
        {
            return Parse(File.ReadAllText(path), path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new UsageException($"The suppression file '{path}' cannot be read: {ex.Message}");
        }
    }

    /// <summary>
    ///     Parses the text of a suppression file.
    /// </summary>
    /// <param name="json">The JSON text. Must not be null.</param>
    /// <param name="source">The name of the file, for messages. Must not be null.</param>
    /// <returns>The set.</returns>
    /// <exception cref="UsageException">Thrown when the text is not valid or an entry is wrong.</exception>
    public static SuppressionSet Parse(string json, string source)
    {
        ArgumentNullException.ThrowIfNull(json);
        ArgumentNullException.ThrowIfNull(source);
        var options = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        try
        {
            using var document = JsonDocument.Parse(json, options);
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty("suppressions", out var list)
                || list.ValueKind != JsonValueKind.Array)
            {
                throw new UsageException($"{source}: the file must be an object with a 'suppressions' array.");
            }

            var entries = new List<SuppressionEntry>();
            var index = 0;
            foreach (var element in list.EnumerateArray())
            {
                index++;
                entries.Add(ParseEntry(element, $"{source}: suppression {index}"));
            }

            return new SuppressionSet(entries);
        }
        catch (JsonException ex)
        {
            throw new UsageException($"{source}: not valid JSON: {ex.Message}");
        }
    }

    /// <summary>
    ///     Marks a finding with the reason of the first entry that covers it.
    /// </summary>
    /// <param name="finding">The finding. Must not be null.</param>
    /// <param name="displayPath">The display path of its file. Must not be null.</param>
    /// <returns>The finding with the reason when an entry covers it; otherwise the finding itself.</returns>
    public Finding Apply(Finding finding, string displayPath)
    {
        ArgumentNullException.ThrowIfNull(finding);
        ArgumentNullException.ThrowIfNull(displayPath);
        if (!finding.Kind.IsFailure() || finding.SuppressionReason is not null)
        {
            return finding;
        }

        var covering = _entries.FirstOrDefault(entry => entry.Covers(finding, displayPath));
        return covering is null ? finding : finding with { SuppressionReason = covering.Reason };
    }

    /// <summary>
    ///     Parses one entry.
    /// </summary>
    /// <param name="element">The JSON object.</param>
    /// <param name="where">Where the entry is, for messages.</param>
    /// <returns>The entry.</returns>
    /// <exception cref="UsageException">Thrown when the entry is wrong.</exception>
    private static SuppressionEntry ParseEntry(JsonElement element, string where)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            throw new UsageException($"{where}: must be an object.");
        }

        FindingKind? kind = null;
        string? rule = null;
        string? config = null;
        string? path = null;
        int? line = null;
        string? contains = null;
        string? reason = null;
        foreach (var property in element.EnumerateObject())
        {
            switch (property.Name)
            {
                case "kind":
                    var name = Text(property, where);
                    if (!FindingKinds.TryParse(name, out var parsed) || !parsed.IsFailure())
                    {
                        throw new UsageException($"{where}: '{name}' is not a failure kind.");
                    }

                    kind = parsed;
                    break;
                case "rule":
                    rule = Text(property, where);
                    break;
                case "config":
                    config = Text(property, where);
                    break;
                case "path":
                    path = Text(property, where);
                    break;
                case "contains":
                    contains = Text(property, where);
                    break;
                case "reason":
                    reason = Text(property, where);
                    break;
                case "line":
                    if (property.Value.ValueKind != JsonValueKind.Number || !property.Value.TryGetInt32(out var number) || number < 1)
                    {
                        throw new UsageException($"{where}: 'line' must be a positive whole number.");
                    }

                    line = number;
                    break;
                default:
                    throw new UsageException($"{where}: unknown field '{property.Name}'.");
            }
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new UsageException($"{where}: 'reason' is required.");
        }

        try
        {
            return new SuppressionEntry(kind, rule, config, path, line, contains, reason);
        }
        catch (ArgumentException ex) when (path is not null)
        {
            throw new UsageException($"{where}: {ex.Message}");
        }
    }

    /// <summary>
    ///     Reads a string property.
    /// </summary>
    /// <param name="property">The property.</param>
    /// <param name="where">Where the entry is, for messages.</param>
    /// <returns>The text.</returns>
    /// <exception cref="UsageException">Thrown when the value is not a string.</exception>
    private static string Text(JsonProperty property, string where)
    {
        if (property.Value.ValueKind != JsonValueKind.String)
        {
            throw new UsageException($"{where}: '{property.Name}' must be a string.");
        }

        return property.Value.GetString() ?? string.Empty;
    }
}
