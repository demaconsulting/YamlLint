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
///     The catalog of lint rules: every rule name that yamllint knows and the rules that this version
///     implements.
/// </summary>
/// <remarks>
///     Use the catalog to validate or list rule names before putting them in settings: the 23 names in
///     <see cref="RuleIds"/> are the only names that a configuration or <c>YamlLintSettings.WithRule</c>
///     accepts, and <see cref="ImplementedRuleIds"/> are the ones that report problems. A rule that is known
///     but not implemented is accepted in configuration (so that existing yamllint configurations load) but
///     is not checked, and its options are accepted without validation. The catalog is read-only: it cannot
///     be extended by callers. All members are stateless, perform no I/O, and are safe for concurrent use.
/// </remarks>
public static class RuleCatalog
{
    /// <summary>
    ///     All rule names that yamllint defines, in ordinal order.
    /// </summary>
    private static readonly string[] KnownRuleIds =
    [
        "anchors",
        "braces",
        "brackets",
        "colons",
        "commas",
        "comments",
        "comments-indentation",
        "document-end",
        "document-start",
        "empty-lines",
        "empty-values",
        "float-values",
        "hyphens",
        "indentation",
        "key-duplicates",
        "key-ordering",
        "line-length",
        "new-line-at-end-of-file",
        "new-lines",
        "octal-values",
        "quoted-strings",
        "trailing-spaces",
        "truthy"
    ];

    /// <summary>
    ///     The descriptors of the implemented rules. Add one entry per rule when it is implemented.
    /// </summary>
    private static readonly RuleDescriptor[] ImplementedDescriptors =
    [
        AnchorsRule.Descriptor,
        BracesRule.Descriptor,
        BracketsRule.Descriptor,
        ColonsRule.Descriptor,
        CommasRule.Descriptor,
        CommentsIndentationRule.Descriptor,
        CommentsRule.Descriptor,
        DocumentEndRule.Descriptor,
        DocumentStartRule.Descriptor,
        EmptyLinesRule.Descriptor,
        EmptyValuesRule.Descriptor,
        FloatValuesRule.Descriptor,
        HyphensRule.Descriptor,
        IndentationRule.Descriptor,
        KeyDuplicatesRule.Descriptor,
        KeyOrderingRule.Descriptor,
        LineLengthRule.Descriptor,
        NewLineAtEndOfFileRule.Descriptor,
        NewLinesRule.Descriptor,
        OctalValuesRule.Descriptor,
        QuotedStringsRule.Descriptor,
        TrailingSpacesRule.Descriptor,
        TruthyRule.Descriptor
    ];

    /// <summary>
    ///     The identifiers of the implemented rules, in ordinal order.
    /// </summary>
    private static readonly string[] ImplementedIds =
        [.. ImplementedDescriptors.Select(d => d.Id).Order(StringComparer.Ordinal)];

    /// <summary>
    ///     Gets the names of all rules that yamllint defines, in ordinal order.
    /// </summary>
    /// <remarks>
    ///     These are the names that configuration files may use. The list is fixed for a release and is a
    ///     read-only wrapper: casting it to an array or list to change the catalog is not possible.
    /// </remarks>
    public static IReadOnlyList<string> RuleIds { get; } = Array.AsReadOnly(KnownRuleIds);

    /// <summary>
    ///     Gets the names of the rules that this version checks, in ordinal order.
    /// </summary>
    /// <remarks>
    ///     Always a subset of <see cref="RuleIds"/>. The list is a read-only wrapper, like <see cref="RuleIds"/>.
    /// </remarks>
    public static IReadOnlyList<string> ImplementedRuleIds { get; } = Array.AsReadOnly(ImplementedIds);

    /// <summary>
    ///     Gets the descriptors of the implemented rules, for the linting engine and for tests.
    /// </summary>
    internal static IReadOnlyList<RuleDescriptor> Descriptors { get; } = Array.AsReadOnly(ImplementedDescriptors);

    /// <summary>
    ///     Determines whether a name is a rule that yamllint defines.
    /// </summary>
    /// <param name="ruleId">The rule name; compared case-sensitively.</param>
    /// <returns><see langword="true"/> when the name is in <see cref="RuleIds"/>; <see langword="false"/> otherwise, including for <see langword="null"/>.</returns>
    public static bool IsKnown(string ruleId) =>
        ruleId is not null && Array.BinarySearch(KnownRuleIds, ruleId, StringComparer.Ordinal) >= 0;

    /// <summary>
    ///     Determines whether this version checks a rule.
    /// </summary>
    /// <param name="ruleId">The rule name; compared case-sensitively.</param>
    /// <returns><see langword="true"/> when the name is in <see cref="ImplementedRuleIds"/>; <see langword="false"/> otherwise, including for <see langword="null"/>.</returns>
    public static bool IsImplemented(string ruleId) =>
        ruleId is not null && Array.BinarySearch(ImplementedIds, ruleId, StringComparer.Ordinal) >= 0;

    /// <summary>
    ///     Gets how much of what a rule reports the fixing engine can fix.
    /// </summary>
    /// <param name="ruleId">The rule name; compared case-sensitively.</param>
    /// <returns>
    ///     The fixability of the rule; <see cref="RuleFixability.None"/> for a rule that is not implemented yet,
    ///     for a name that is not a rule, and for <see langword="null"/>.
    /// </returns>
    public static RuleFixability GetFixability(string ruleId) =>
        ruleId is null
            ? RuleFixability.None
            : ImplementedDescriptors.FirstOrDefault(d => string.Equals(d.Id, ruleId, StringComparison.Ordinal))?.Fixability
              ?? RuleFixability.None;

    /// <summary>
    ///     Gets whether the fixes of a rule are applied by default or only when unsafe fixes are enabled.
    /// </summary>
    /// <param name="ruleId">The rule name; compared case-sensitively.</param>
    /// <returns>
    ///     <see cref="FixSafety.Unsafe"/> for a rule whose fixes change how a value is written or the order of keys;
    ///     <see cref="FixSafety.Safe"/> for every other name, including a rule without a fix and <see langword="null"/>.
    /// </returns>
    public static FixSafety GetFixSafety(string ruleId) =>
        ruleId is null
            ? FixSafety.Safe
            : ImplementedDescriptors.FirstOrDefault(d => string.Equals(d.Id, ruleId, StringComparison.Ordinal))?.Safety
              ?? FixSafety.Safe;

    /// <summary>
    ///     Creates a rule from its name and explicitly set options.
    /// </summary>
    /// <param name="id">The rule name. Must be a name in <see cref="RuleIds"/>.</param>
    /// <param name="options">The explicitly set options; rule defaults apply to the others. Must not be <see langword="null"/>.</param>
    /// <returns>
    ///     The created rule; every option problem when the options are invalid; or neither when the rule is
    ///     known but not implemented (its options are accepted without validation).
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> or <paramref name="options"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="id"/> is not a known rule name.</exception>
    internal static RuleCreation Create(string id, IReadOnlyDictionary<string, OptionValue> options) =>
        Create(ImplementedDescriptors, id, options);

    /// <summary>
    ///     Creates a rule from a given list of implemented descriptors; the seam that lets tests exercise
    ///     creation independently of which rules are implemented.
    /// </summary>
    /// <param name="descriptors">The descriptors of the implemented rules. Must not be <see langword="null"/>.</param>
    /// <param name="id">The rule name. Must be a name in <see cref="RuleIds"/>.</param>
    /// <param name="options">The explicitly set options. Must not be <see langword="null"/>.</param>
    /// <returns>
    ///     The result of the matching descriptor's factory, or a result with neither rule nor problems when
    ///     no descriptor has the name.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="descriptors"/>, <paramref name="id"/>, or <paramref name="options"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="id"/> is not a known rule name.</exception>
    internal static RuleCreation Create(
        IReadOnlyList<RuleDescriptor> descriptors,
        string id,
        IReadOnlyDictionary<string, OptionValue> options)
    {
        ArgumentNullException.ThrowIfNull(descriptors);
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(options);

        // An unknown name is a programming error here: configuration validates names before creating rules
        if (!IsKnown(id))
        {
            throw new ArgumentException($"Unknown rule name: {id}", nameof(id));
        }

        // Known but not implemented: accept the options unchecked and return no rule
        var match = descriptors.FirstOrDefault(d => string.Equals(d.Id, id, StringComparison.Ordinal));
        return match is null ? RuleCreation.NotImplemented() : match.Create(options);
    }
}
