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

using System.Collections.ObjectModel;
using DemaConsulting.YamlLint.FileSelection;
using DemaConsulting.YamlLint.Rules;

namespace DemaConsulting.YamlLint.Configuration;

/// <summary>
///     The complete settings of a lint run: the file patterns, the ignored paths, and the settings of every
///     rule that yamllint defines.
/// </summary>
/// <remarks>
///     <para>
///         The settings can be loaded from a yamllint-format configuration with <see cref="SettingsLoader"/>,
///         taken from the built-in <see cref="Default"/> and <see cref="Relaxed"/> presets, or built in code
///         by changing a preset with <see cref="WithRule"/> or a <c>with</c> expression.
///     </para>
///     <para>
///         The record is immutable: every collection is copied when it is assigned, and the settings of all
///         23 rules are always present (a rule that was not given is disabled). A new instance has no rule
///         enabled, which is what a yamllint configuration that does not extend another one means; start from
///         <see cref="Default"/> to get yamllint's usual rules. Equality compares collections by reference.
///         The collections that the properties return are read-only wrappers, so they cannot be changed by
///         casting.
///         Instances are safe for concurrent use.
///     </para>
/// </remarks>
public sealed record YamlLintSettings
{
    /// <summary>
    ///     The file patterns of a configuration that does not state any: the ones that yamllint uses.
    /// </summary>
    private static readonly ReadOnlyCollection<string> DefaultYamlFiles = Array.AsReadOnly(["*.yaml", "*.yml", ".yamllint"]);

    /// <summary>
    ///     The rule settings of a new instance: every rule disabled.
    /// </summary>
    private static readonly ReadOnlyDictionary<string, RuleSettings> AllDisabled = Normalize(null);

    /// <summary>
    ///     The backing store of <see cref="YamlFiles"/>.
    /// </summary>
    private readonly IReadOnlyList<string> _yamlFiles = DefaultYamlFiles;

    /// <summary>
    ///     The backing store of <see cref="Rules"/>.
    /// </summary>
    private readonly IReadOnlyDictionary<string, RuleSettings> _rules = AllDisabled;

    /// <summary>
    ///     Gets the settings of yamllint's <c>default</c> configuration.
    /// </summary>
    /// <remarks>
    ///     Thirteen rules report errors, four report warnings (<c>comments</c>, <c>comments-indentation</c>,
    ///     <c>document-start</c>, and <c>truthy</c>), and the others are disabled.
    /// </remarks>
    public static YamlLintSettings Default => Presets.Default;

    /// <summary>
    ///     Gets the settings of yamllint's <c>relaxed</c> configuration, which extends <see cref="Default"/>
    ///     with more tolerant levels and options.
    /// </summary>
    public static YamlLintSettings Relaxed => Presets.Relaxed;

    /// <summary>
    ///     Gets the patterns that decide which files found in a directory are YAML files, in the syntax of
    ///     <see cref="IgnorePatternSet"/>; <c>*.yaml</c>, <c>*.yml</c>, and <c>.yamllint</c> by default.
    /// </summary>
    /// <remarks>
    ///     Assigning a list copies it, and the returned list is a read-only wrapper, so a caller cannot change
    ///     the settings (or the shared presets) by casting it to an array. A file that is named explicitly is
    ///     linted whether or not it matches.
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown when a <see langword="null"/> list or element is assigned.</exception>
    public IReadOnlyList<string> YamlFiles
    {
        get => _yamlFiles;
        init
        {
            ArgumentNullException.ThrowIfNull(value);
            var copy = value.ToArray();
            if (copy.Any(item => item is null))
            {
                throw new ArgumentNullException(nameof(value), "A file pattern must not be null.");
            }

            _yamlFiles = Array.AsReadOnly(copy);
        }
    }

    /// <summary>
    ///     Gets the paths that no rule checks, relative to the root of the settings, or <see langword="null"/>
    ///     when no path is ignored.
    /// </summary>
    public IgnorePatternSet? Ignore { get; init; }

    /// <summary>
    ///     Gets the locale name of the configuration, or <see langword="null"/> when none was given.
    /// </summary>
    /// <remarks>
    ///     The value is accepted and kept for configurations that set it. No implemented rule uses it yet;
    ///     it is meant for the <c>key-ordering</c> rule.
    /// </remarks>
    public string? Locale { get; init; }

    /// <summary>
    ///     Gets the settings of every rule, by rule name.
    /// </summary>
    /// <remarks>
    ///     The dictionary always holds an entry for each of the 23 names in <see cref="RuleCatalog.RuleIds"/>:
    ///     assigning a dictionary copies it and gives a rule that is missing the settings of a disabled rule.
    ///     An assigned <see langword="null"/> disables every rule.
    /// </remarks>
    /// <exception cref="ArgumentException">Thrown when the assigned dictionary has a name that is not a rule name, or a <see langword="null"/> value.</exception>
    public IReadOnlyDictionary<string, RuleSettings> Rules
    {
        get => _rules;
        init => _rules = Normalize(value);
    }

    /// <summary>
    ///     Gets the settings of one rule.
    /// </summary>
    /// <param name="ruleId">The rule name, for example <c>line-length</c>. Must not be <see langword="null"/>.</param>
    /// <returns>The settings of the rule.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="ruleId"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="ruleId"/> is not a rule name that yamllint defines.</exception>
    public RuleSettings GetRule(string ruleId)
    {
        ArgumentNullException.ThrowIfNull(ruleId);
        if (!_rules.TryGetValue(ruleId, out var rule))
        {
            throw new ArgumentException($"Unknown rule name: {ruleId}", nameof(ruleId));
        }

        return rule;
    }

    /// <summary>
    ///     Creates a copy of these settings with the settings of one rule replaced.
    /// </summary>
    /// <param name="ruleId">The rule name. Must not be <see langword="null"/>.</param>
    /// <param name="rule">The new settings of the rule. Must not be <see langword="null"/>.</param>
    /// <returns>New settings; this instance is not changed.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="ruleId"/> or <paramref name="rule"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="ruleId"/> is not a rule name that yamllint defines.</exception>
    public YamlLintSettings WithRule(string ruleId, RuleSettings rule)
    {
        ArgumentNullException.ThrowIfNull(ruleId);
        ArgumentNullException.ThrowIfNull(rule);
        if (!RuleCatalog.IsKnown(ruleId))
        {
            throw new ArgumentException($"Unknown rule name: {ruleId}", nameof(ruleId));
        }

        var rules = new Dictionary<string, RuleSettings>(_rules, StringComparer.Ordinal) { [ruleId] = rule };
        return this with { Rules = rules };
    }

    /// <summary>
    ///     Creates a copy of these settings with the settings of every rule transformed.
    /// </summary>
    /// <param name="map">
    ///     Receives each rule name and its current settings and returns the new settings. Called once per rule,
    ///     in the order of <see cref="RuleCatalog.RuleIds"/>. Must not be <see langword="null"/> and must not return <see langword="null"/>.
    /// </param>
    /// <returns>New settings; this instance is not changed.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="map"/> is <see langword="null"/> or returns <see langword="null"/>.</exception>
    public YamlLintSettings WithRules(Func<string, RuleSettings, RuleSettings> map)
    {
        ArgumentNullException.ThrowIfNull(map);
        var rules = new Dictionary<string, RuleSettings>(StringComparer.Ordinal);
        foreach (var id in RuleCatalog.RuleIds)
        {
            rules[id] = map(id, _rules[id]) ?? throw new ArgumentNullException(nameof(map), $"The map returned null for rule {id}.");
        }

        return this with { Rules = rules };
    }

    /// <summary>
    ///     Builds the complete, read-only rule dictionary from a possibly partial one.
    /// </summary>
    /// <param name="rules">The given settings, or <see langword="null"/> for none.</param>
    /// <returns>A dictionary with exactly the 23 rule names in catalog order.</returns>
    /// <exception cref="ArgumentException">Thrown when a name is not a rule name or a value is <see langword="null"/>.</exception>
    private static ReadOnlyDictionary<string, RuleSettings> Normalize(IReadOnlyDictionary<string, RuleSettings>? rules)
    {
        if (rules is not null)
        {
            foreach (var (name, value) in rules)
            {
                // Validate every given entry, so a misspelled rule name is caught where it is assigned
                if (!RuleCatalog.IsKnown(name))
                {
                    throw new ArgumentException($"Unknown rule name: {name}", nameof(rules));
                }

                if (value is null)
                {
                    throw new ArgumentException($"The settings of rule {name} must not be null.", nameof(rules));
                }
            }
        }

        var complete = new Dictionary<string, RuleSettings>(StringComparer.Ordinal);
        foreach (var id in RuleCatalog.RuleIds)
        {
            complete[id] = rules is not null && rules.TryGetValue(id, out var given) ? given : RuleSettings.Disable();
        }

        return new ReadOnlyDictionary<string, RuleSettings>(complete);
    }
}
