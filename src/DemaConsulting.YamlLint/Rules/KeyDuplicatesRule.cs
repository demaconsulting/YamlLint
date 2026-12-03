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
///         synchronous and cannot be canceled.
///     </para>
///     <para>
///         The rule is report-only: it implements <see cref="ILintRule"/> and not <see cref="IFixableRule"/>, with
///         no unsafe fix either. Every way to resolve a repeated key (delete one entry, merge the values, rename a
///         key) changes the data in a way that only the author can choose, and a loader that keeps the last value
///         would make a deletion silently lose the earlier one.
///     </para>
/// </remarks>
internal sealed class KeyDuplicatesRule : ILintRule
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
    ///     <c>forbid-duplicated-merge-keys</c>; it has no fix.
    /// </summary>
    public static RuleDescriptor Descriptor { get; } = new("key-duplicates", options =>
    {
        var reader = new OptionReader(options, "forbid-duplicated-merge-keys");
        var forbidMergeKeys = reader.ReadBoolean("forbid-duplicated-merge-keys", false);
        return RuleCreation.FromReader(reader, () => new KeyDuplicatesRule(forbidMergeKeys));
    });

    /// <inheritdoc/>
    public string Id => "key-duplicates";

    /// <inheritdoc/>
    public IEnumerable<RuleFinding> Check(SourceDocument document)
    {
        // Validate eagerly: an iterator method would only throw when the sequence is first enumerated
        ArgumentNullException.ThrowIfNull(document);
        return FindDuplicates(document);
    }

    /// <summary>
    ///     Finds the entries that repeat a key of their mapping.
    /// </summary>
    /// <param name="document">The document to check.</param>
    /// <returns>The findings in the order of the text.</returns>
    private List<RuleFinding> FindDuplicates(SourceDocument document)
    {
        var stream = document.Tokens;
        var found = new List<(int Token, RuleFinding Finding)>();
        foreach (var mapping in MappingKeyReader.Read(stream))
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in mapping.Entries.Where(e => e.Key is not null))
            {
                var key = entry.Key!;
                if (!seen.Add(key) && (key != MergeKey || _forbidMergeKeys))
                {
                    var start = stream.Tokens[entry.ScalarTokenIndex].Start;
                    found.Add((entry.ScalarTokenIndex, new RuleFinding(start.Line, start.Column, $"duplication of key \"{key}\" in mapping")));
                }
            }
        }

        // The mappings are listed outer before inner, so put the findings in the order of the text
        return [.. found.OrderBy(f => f.Token).Select(f => f.Finding)];
    }
}
