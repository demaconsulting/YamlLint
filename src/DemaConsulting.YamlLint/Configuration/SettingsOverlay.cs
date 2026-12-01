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

using DemaConsulting.YamlLint.Rules;

namespace DemaConsulting.YamlLint.Configuration;

/// <summary>
///     Applies what a configuration file says on top of the settings that it extends.
/// </summary>
/// <remarks>
///     <para>
///         The rules of the overlay follow yamllint, with one documented difference. For a rule: a file that
///         disables it replaces whatever the base had; a file that enables it, or gives a mapping, starts from
///         the base settings when the base rule is enabled (the level is replaced only when the file states
///         one, the options are merged option by option with the file winning, and the ignore set is replaced
///         only when the file gives one), and starts from nothing when the base rule is disabled. For the
///         top-level values (file patterns, ignored paths, and locale) a value that the file states
///         replaces the base value and an absent value inherits it; yamllint keeps the base ignore list,
///         which makes it impossible to override.
///     </para>
///     <para>
///         The class is stateless and safe for concurrent use.
///     </para>
/// </remarks>
internal static class SettingsOverlay
{
    /// <summary>
    ///     Applies one file's settings on top of the settings it extends.
    /// </summary>
    /// <param name="baseSettings">The settings that the file extends. Must not be <see langword="null"/>.</param>
    /// <param name="layer">What the file says. Must not be <see langword="null"/>.</param>
    /// <returns>The combined settings; <paramref name="baseSettings"/> is not changed.</returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>.</exception>
    public static YamlLintSettings Apply(YamlLintSettings baseSettings, ConfigLayer layer)
    {
        ArgumentNullException.ThrowIfNull(baseSettings);
        ArgumentNullException.ThrowIfNull(layer);

        // Combine each rule that the file mentions; the other rules keep the base settings
        var rules = new Dictionary<string, RuleSettings>(baseSettings.Rules, StringComparer.Ordinal);
        foreach (var (id, rule) in layer.Rules)
        {
            rules[id] = Combine(baseSettings.GetRule(id), rule);
        }

        return baseSettings with
        {
            YamlFiles = layer.YamlFiles ?? baseSettings.YamlFiles,
            Ignore = layer.Ignore ?? baseSettings.Ignore,
            Locale = layer.Locale ?? baseSettings.Locale,
            Rules = rules
        };
    }

    /// <summary>
    ///     Combines the settings of one rule with what a file says about it.
    /// </summary>
    /// <param name="baseRule">The settings of the extended configuration.</param>
    /// <param name="rule">What the file says.</param>
    /// <returns>The combined settings.</returns>
    private static RuleSettings Combine(RuleSettings baseRule, RuleOverride rule)
    {
        // Disabling replaces everything, including the options and the ignore set of the base
        if (!rule.Enabled)
        {
            return RuleSettings.Disable();
        }

        // A rule that the base had disabled starts again: its old options do not come back
        if (!baseRule.Enabled)
        {
            return new RuleSettings
            {
                Enabled = true,
                Level = rule.Level ?? RuleLevel.Error,
                Options = rule.Options,
                Ignore = rule.Ignore
            };
        }

        // An enabled base rule is adjusted: stated parts win, the rest is inherited
        var options = new Dictionary<string, OptionValue>(baseRule.Options, StringComparer.Ordinal);
        foreach (var (name, value) in rule.Options)
        {
            options[name] = value;
        }

        return new RuleSettings
        {
            Enabled = true,
            Level = rule.Level ?? baseRule.Level,
            Options = options,
            Ignore = rule.Ignore ?? baseRule.Ignore
        };
    }
}
