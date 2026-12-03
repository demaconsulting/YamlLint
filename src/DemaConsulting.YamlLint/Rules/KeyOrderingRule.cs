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
///     The <c>key-ordering</c> rule: requires the keys of every mapping to be in alphabetical order.
/// </summary>
/// <remarks>
///     <para>
///         Keys are compared by Unicode code point, so the order is case-sensitive and not accent-friendly
///         (<c>B</c> sorts before <c>a</c>, and <c>é</c> after <c>z</c>). The option <c>ignored-keys</c> (default: no
///         patterns) is a list of regular expressions; a key that a pattern matches anywhere in the key is left
///         out of the check: it is never reported and never makes a later key out of order. The finding is
///         <c>wrong ordering of key "NAME" in mapping</c>, at the first character of the key. A key is compared with
///         the last key before it that was in order; a key that is out of order is reported and does not become
///         the key that later keys are compared with. A key that has an anchor or a tag, an alias, or a collection
///         is not checked, and a single pair inside a flow sequence is not a mapping.
///     </para>
///     <para>
///         The rule checks the tokens of the document that the YAML scanner read before a failure, and only those
///         that are followed by two more tokens. The rule instance is immutable and safe for concurrent use; it is
///         synchronous and cannot be canceled. <see cref="FindViolations"/> gives a fixer the entries that are
///         out of order with their mappings.
///     </para>
///     <para>
///         The fix sorts the entries of a mapping whose keys are out of order, by the same comparison. An entry keeps
///         its leading comments, its value, and the comments in them; blank lines and detached comments stay where
///         they are. Entries that the rule does not check (keys that have an anchor or a tag, aliases, collections,
///         and ignored keys) keep their position. The fix declares the relaxation of the key order. Nested mappings
///         are sorted in the passes after the mapping that contains them.
///     </para>
/// </remarks>
internal sealed class KeyOrderingRule : IFixableRule
{
    /// <summary>
    ///     The patterns of the keys that are left out of the check.
    /// </summary>
    private readonly PatternSet _ignored;

    /// <summary>
    ///     Initializes a new instance of the <see cref="KeyOrderingRule"/> class.
    /// </summary>
    /// <param name="ignored">The patterns of the keys that are left out of the check.</param>
    private KeyOrderingRule(PatternSet ignored)
    {
        _ignored = ignored;
    }

    /// <summary>
    ///     Gets the descriptor that registers the rule with the catalog. The rule accepts the option
    ///     <c>ignored-keys</c>.
    /// </summary>
    public static RuleDescriptor Descriptor { get; } = new("key-ordering", options =>
    {
        var reader = new OptionReader(options, "ignored-keys");
        var ignored = reader.ReadPatterns("ignored-keys");
        return RuleCreation.FromReader(reader, () => new KeyOrderingRule(ignored));
    }, RuleFixability.Partial, FixSafety.Unsafe);

    /// <inheritdoc/>
    public string Id => "key-ordering";

    /// <inheritdoc/>
    public FixPhase Phase => FixPhase.Layout;

    /// <inheritdoc/>
    public DataRelaxation Relaxation => DataRelaxation.KeyOrder;

    /// <inheritdoc/>
    public FixSafety Safety => FixSafety.Unsafe;

    /// <summary>
    ///     Compares two keys by Unicode code point.
    /// </summary>
    /// <param name="left">The first key. Must not be <see langword="null"/>.</param>
    /// <param name="right">The second key. Must not be <see langword="null"/>.</param>
    /// <returns>A negative number when <paramref name="left"/> sorts first, 0 when they are equal, and a positive number otherwise.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="left"/> or <paramref name="right"/> is <see langword="null"/>.</exception>
    public static int Compare(string left, string right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        // UTF-16 order differs from code point order for characters outside the Basic Multilingual Plane
        using var leftRunes = left.EnumerateRunes().GetEnumerator();
        using var rightRunes = right.EnumerateRunes().GetEnumerator();
        while (true)
        {
            var hasLeft = leftRunes.MoveNext();
            var hasRight = rightRunes.MoveNext();
            if (!hasLeft || !hasRight)
            {
                return hasLeft.CompareTo(hasRight);
            }

            var difference = leftRunes.Current.Value.CompareTo(rightRunes.Current.Value);
            if (difference != 0)
            {
                return difference;
            }
        }
    }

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
    ///     Finds the entries that are out of order, each with the edits that sort its mapping.
    /// </summary>
    /// <param name="document">The document to check.</param>
    /// <returns>The fixes in the order of the text; the fixes of one mapping have the same edits.</returns>
    private List<RuleFix> FindFixes(SourceDocument document)
    {
        var stream = document.Tokens;
        var sorting = new Dictionary<MappingKeys, IReadOnlyList<TextEdit>>(ReferenceEqualityComparer.Instance);
        var fixes = new List<RuleFix>();
        foreach (var violation in FindViolations(stream))
        {
            if (!sorting.TryGetValue(violation.Mapping, out var edits))
            {
                edits = Sort(document, violation.Mapping);
                sorting[violation.Mapping] = edits;
            }

            var start = stream.Tokens[violation.Entry.ScalarTokenIndex].Start;
            var finding = new RuleFinding(start.Line, start.Column, $"wrong ordering of key \"{violation.Entry.Key}\" in mapping");
            fixes.Add(new RuleFix(finding, edits));
        }

        return fixes;
    }

    /// <summary>
    ///     Builds the edits that sort the entries of a mapping.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="mapping">The mapping.</param>
    /// <returns>The edits; none when the entries cannot be moved safely.</returns>
    private IReadOnlyList<TextEdit> Sort(SourceDocument document, MappingKeys mapping)
    {
        var layout = MappingEntryLayout.Read(document, mapping);
        if (layout is null)
        {
            return [];
        }

        // The entries that are checked take the places of the checked entries in sorted order; the others stay
        var entries = mapping.Entries;
        var places = Enumerable.Range(0, entries.Count).Where(i => entries[i].Key is not null && !IsIgnored(entries[i].Key!)).ToList();
        var sorted = places.OrderBy(i => entries[i].Key!, Comparer<string>.Create(Compare)).ToList();
        var order = Enumerable.Range(0, entries.Count).ToArray();
        for (var i = 0; i < places.Count; i++)
        {
            order[places[i]] = sorted[i];
        }

        return MappingEntryLayout.Reorder(layout, order);
    }

    /// <summary>
    ///     Determines whether a key is left out of the check by the option <c>ignored-keys</c>.
    /// </summary>
    /// <param name="key">The decoded key. Must not be <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when a pattern matches anywhere in the key.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="key"/> is <see langword="null"/>.</exception>
    public bool IsIgnored(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return _ignored.IsMatch(key);
    }

    /// <summary>
    ///     Finds the entries that are listed out of order, with the data that a fixer needs.
    /// </summary>
    /// <param name="stream">The token view of the document. Must not be <see langword="null"/>.</param>
    /// <returns>The entries that are out of order in document order.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="stream"/> is <see langword="null"/>.</exception>
    public IReadOnlyList<KeyOrderViolation> FindViolations(TokenStream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        var found = new List<KeyOrderViolation>();
        foreach (var mapping in MappingKeyReader.Read(stream))
        {
            MappingKeyEntry? last = null;
            foreach (var entry in mapping.Entries.Where(e => e.Key is not null && !IsIgnored(e.Key)))
            {
                if (last is not null && Compare(entry.Key!, last.Key!) < 0)
                {
                    found.Add(new KeyOrderViolation(mapping, entry, last));
                }
                else
                {
                    last = entry;
                }
            }
        }

        // The mappings are listed outer before inner, so put the findings in the order of the text
        return found.OrderBy(v => v.Entry.ScalarTokenIndex).ToList().AsReadOnly();
    }
}
