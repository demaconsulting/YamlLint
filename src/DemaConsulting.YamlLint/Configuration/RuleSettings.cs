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
///     The settings of one lint rule: whether it runs, at which level it reports, the options that were set
///     explicitly, and the files it ignores.
/// </summary>
/// <remarks>
///     Only the options that were set explicitly are stored; the defaults of an option belong to the rule and
///     are applied when the rule is created. The record is immutable: the options are copied when they are
///     assigned, so changing the dictionary that was passed in does not change the settings. Equality
///     compares the options and the ignore set by reference. Instances are safe for concurrent use.
/// </remarks>
public sealed record RuleSettings
{
    /// <summary>
    ///     The options of a rule that sets none.
    /// </summary>
    private static readonly ReadOnlyDictionary<string, OptionValue> NoOptions =
        new(new Dictionary<string, OptionValue>(StringComparer.Ordinal));

    /// <summary>
    ///     The backing store of <see cref="Options"/>.
    /// </summary>
    private readonly IReadOnlyDictionary<string, OptionValue> _options = NoOptions;

    /// <summary>
    ///     Gets a value indicating whether the rule runs.
    /// </summary>
    public bool Enabled { get; init; }

    /// <summary>
    ///     Gets the level at which the rule reports its problems; <see cref="RuleLevel.Error"/> by default.
    /// </summary>
    public RuleLevel Level { get; init; } = RuleLevel.Error;

    /// <summary>
    ///     Gets the options that were set explicitly, by option name.
    /// </summary>
    /// <remarks>
    ///     Assigning a dictionary copies it; names are compared with ordinal comparison. An assigned <see langword="null"/>
    ///     is treated as no options. Every name and value is validated on assignment, as <see cref="Enable"/> does.
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown when the dictionary that is assigned contains an entry with a <see langword="null"/> name or value.</exception>
    public IReadOnlyDictionary<string, OptionValue> Options
    {
        get => _options;
        init => _options = Copy(value);
    }

    /// <summary>
    ///     Gets the paths that this rule skips, relative to the root of the settings, or <see langword="null"/>
    ///     when the rule skips none.
    /// </summary>
    public IgnorePatternSet? Ignore { get; init; }

    /// <summary>
    ///     Creates the settings of an enabled rule.
    /// </summary>
    /// <param name="level">The level at which the rule reports; an error by default.</param>
    /// <param name="options">The options to set explicitly; none by default. A later option replaces an earlier one of the same name.</param>
    /// <returns>Enabled settings with the given level and options.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="options"/> contains an entry with a <see langword="null"/> name or value.</exception>
    public static RuleSettings Enable(RuleLevel level = RuleLevel.Error, params (string Name, OptionValue Value)[] options)
    {
        // Later entries win, so the options are added through the indexer rather than Add
        var map = new Dictionary<string, OptionValue>(StringComparer.Ordinal);
        foreach (var (name, value) in options ?? [])
        {
            if (name is null || value is null)
            {
                throw new ArgumentNullException(nameof(options), "An option must have a name and a value.");
            }
            map[name] = value;
        }

        return new RuleSettings { Enabled = true, Level = level, Options = map };
    }

    /// <summary>
    ///     Creates the settings of a rule that does not run.
    /// </summary>
    /// <returns>Settings with <see cref="Enabled"/> <see langword="false"/> and nothing else set.</returns>
    public static RuleSettings Disable() => new() { Enabled = false };

    /// <summary>
    ///     Copies an option dictionary into a read-only dictionary, rejecting a missing name or value.
    /// </summary>
    /// <param name="options">The options to copy, or <see langword="null"/> for none.</param>
    /// <returns>A read-only copy that compares names with ordinal comparison.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="options"/> contains an entry with a <see langword="null"/> name or value.</exception>
    private static ReadOnlyDictionary<string, OptionValue> Copy(IReadOnlyDictionary<string, OptionValue>? options)
    {
        if (options is null || options.Count == 0)
        {
            return NoOptions;
        }

        var map = new Dictionary<string, OptionValue>(StringComparer.Ordinal);
        foreach (var (name, value) in options)
        {
            if (name is null || value is null)
            {
                throw new ArgumentNullException(nameof(options), "An option must have a name and a value.");
            }
            map[name] = value;
        }

        return new ReadOnlyDictionary<string, OptionValue>(map);
    }
}
