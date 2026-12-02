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
///     The <c>key-duplicates</c> rule: forbids a key that appears more than once in a mapping.
/// </summary>
/// <remarks>
///     <para>
///         The option <c>forbid-duplicated-merge-keys</c> (default <see langword="false"/>) also forbids the merge key
///         <c>&lt;&lt;</c> more than once in a mapping; by default a repeated merge key is allowed. The finding is
///         <c>duplication of key "NAME" in mapping</c>, at the first character of the key that repeats. Keys are
///         compared by their decoded value, so <c>a</c>, <c>"a"</c>, and an explicit key <c>? a</c> are the same key and
///         <c>1</c> and <c>01</c> are different keys. A key that has an anchor or a tag, an alias, or a collection is
///         not compared. A single pair inside a flow sequence (<c>[a: 1, a: 2]</c>) is not a mapping and is not
///         checked.
///     </para>
///     <para>
///         The rule checks the tokens of the document that the YAML scanner read before a failure, and only those
///         that are followed by two more tokens. The rule instance is immutable and safe for concurrent use; it is
///         synchronous and cannot be canceled. <see cref="FindDuplicates"/> gives a fixer the repeated entries with
///         their token spans.
///     </para>
///     <para>
///         The fix keeps the last of the entries that share a key, as a YAML loader does: it removes the entry
///         before each repeat, with its leading comments, its value, and the comments in them, and declares the
///         relaxation of duplicate keys. A repeated merge key has no fix, because every merge key adds its mapping
///         to the data. Two keys that the rule reports as one key but that a loader reads as different keys
///         (<c>1</c> and <c>"1"</c>) have no fix either.
///     </para>
/// </remarks>
internal sealed class KeyDuplicatesRule : IFixableRule
{
    /// <summary>
    ///     The merge key.
    /// </summary>
    private const string MergeKey = "<<";

    /// <summary>
    ///     Whether a repeated merge key is reported.
    /// </summary>
    private readonly bool _forbidMergeKeys;

    /// <summary>
    ///     Initializes a new instance of the <see cref="KeyDuplicatesRule"/> class.
    /// </summary>
    /// <param name="forbidMergeKeys">Whether a repeated merge key is reported.</param>
    private KeyDuplicatesRule(bool forbidMergeKeys)
    {
        _forbidMergeKeys = forbidMergeKeys;
    }

    /// <summary>
    ///     Gets the descriptor that registers the rule with the catalog. The rule accepts the option
    ///     <c>forbid-duplicated-merge-keys</c>.
    /// </summary>
    public static RuleDescriptor Descriptor { get; } = new("key-duplicates", options =>
    {
        var reader = new OptionReader(options, "forbid-duplicated-merge-keys");
        var forbidMergeKeys = reader.ReadBoolean("forbid-duplicated-merge-keys", false);
        return RuleCreation.FromReader(reader, () => new KeyDuplicatesRule(forbidMergeKeys));
    }, RuleFixability.Partial);

    /// <inheritdoc/>
    public string Id => "key-duplicates";

    /// <inheritdoc/>
    public FixPhase Phase => FixPhase.Content;

    /// <inheritdoc/>
    public DataRelaxation Relaxation => DataRelaxation.DuplicateKeys;

    /// <inheritdoc/>
    public IEnumerable<RuleFinding> Check(SourceDocument document)
    {
        // Validate eagerly: an iterator method would only throw when the sequence is first enumerated
        ArgumentNullException.ThrowIfNull(document);
        return FindFixes(document).Select(fix => fix.Finding);
    }

    /// <inheritdoc/>
    public IEnumerable<RuleFix> Analyze(SourceDocument document, FixContext context)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(context);
        return FindFixes(document);
    }

    /// <summary>
    ///     Finds the entries that repeat a key of their mapping, each with the edit that removes the entry before it.
    /// </summary>
    /// <param name="document">The document to check.</param>
    /// <returns>The fixes in the order of the text.</returns>
    private List<RuleFix> FindFixes(SourceDocument document)
    {
        var stream = document.Tokens;
        var found = new List<(int Token, RuleFix Fix)>();
        foreach (var mapping in MappingKeyReader.Read(stream))
        {
            var latest = new Dictionary<string, int>(StringComparer.Ordinal);
            MappingLayout? layout = null;
            var layoutRead = false;
            for (var i = 0; i < mapping.Entries.Count; i++)
            {
                var entry = mapping.Entries[i];
                if (entry.Key is null)
                {
                    continue;
                }

                if (latest.TryGetValue(entry.Key, out var before) && (entry.Key != MergeKey || _forbidMergeKeys))
                {
                    var start = stream.Tokens[entry.ScalarTokenIndex].Start;
                    var finding = new RuleFinding(start.Line, start.Column, $"duplication of key \"{entry.Key}\" in mapping");
                    if (!layoutRead)
                    {
                        layout = MappingEntryLayout.Read(document, mapping);
                        layoutRead = true;
                    }

                    var edit = layout is not null && SameKey(stream, mapping.Entries[before], entry)
                        ? MappingEntryLayout.Remove(layout, before)
                        : null;
                    found.Add((entry.ScalarTokenIndex, edit is { } e ? RuleFix.Of(finding, e) : RuleFix.Unfixable(finding)));
                }

                latest[entry.Key] = i;
            }
        }

        // The mappings are listed outer before inner, so put the findings in the order of the text
        return [.. found.OrderBy(f => f.Token).Select(f => f.Fix)];
    }

    /// <summary>
    ///     Determines whether a loader reads the keys of two entries as one key.
    /// </summary>
    /// <param name="stream">The token view.</param>
    /// <param name="first">The first entry.</param>
    /// <param name="second">The second entry; both have the same decoded key.</param>
    /// <returns>
    ///     <see langword="true"/> when the keys are the same under the rules of YAML 1.1: quoted keys are text, and
    ///     plain keys are text, numbers, or other types by their spelling; the merge key is never the same.
    /// </returns>
    private static bool SameKey(TokenStream stream, MappingKeyEntry first, MappingKeyEntry second) =>
        first.Key != MergeKey
        && string.Equals(LoadedKey(stream.Tokens[first.ScalarTokenIndex]), LoadedKey(stream.Tokens[second.ScalarTokenIndex]), StringComparison.Ordinal);

    /// <summary>
    ///     Gets the canonical form of the key that a scalar token loads to.
    /// </summary>
    /// <param name="token">The scalar token.</param>
    /// <returns>The canonical form, which is the same for keys that a loader reads as one key.</returns>
    private static string LoadedKey(SourceToken token) =>
        token.ScalarStyle == TokenScalarStyle.Plain ? ScalarResolver.Canonical(token.Value) : "str:" + token.Value;

    /// <summary>
    ///     Finds the entries that repeat a key of their mapping, with the spans that a fixer needs.
    /// </summary>
    /// <param name="stream">The token view of the document. Must not be <see langword="null"/>.</param>
    /// <returns>The repeated entries in document order, with the first entry that has the same key.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="stream"/> is <see langword="null"/>.</exception>
    public IReadOnlyList<KeyDuplicate> FindDuplicates(TokenStream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        var found = new List<KeyDuplicate>();
        foreach (var mapping in MappingKeyReader.Read(stream))
        {
            var first = new Dictionary<string, MappingKeyEntry>(StringComparer.Ordinal);
            foreach (var entry in mapping.Entries.Where(e => e.Key is not null))
            {
                var key = entry.Key!;
                if (first.TryGetValue(key, out var original) && (key != MergeKey || _forbidMergeKeys))
                {
                    found.Add(new KeyDuplicate(key, original, entry));
                }
                else
                {
                    first.TryAdd(key, entry);
                }
            }
        }

        // The mappings are listed outer before inner, so put the findings in the order of the text
        return found.OrderBy(d => d.Duplicate.ScalarTokenIndex).ToList().AsReadOnly();
    }
}
