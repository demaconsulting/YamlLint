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
///     The built-in configurations that yamllint calls <c>default</c> and <c>relaxed</c>, built in code.
/// </summary>
/// <remarks>
///     The presets are written down here rather than parsed from YAML text, so that they cannot fail to load
///     and need no I/O. The values follow the yamllint documentation. The options that the presets set are
///     the ones that the rules accept, which the tests verify through the rule catalog. The instances are
///     immutable and shared, and safe for concurrent use.
/// </remarks>
internal static class Presets
{
    /// <summary>
    ///     The name of the default preset in a configuration.
    /// </summary>
    public const string DefaultName = "default";

    /// <summary>
    ///     The name of the relaxed preset in a configuration.
    /// </summary>
    public const string RelaxedName = "relaxed";

    /// <summary>
    ///     Gets the settings of the <c>default</c> preset.
    /// </summary>
    public static YamlLintSettings Default { get; } = CreateDefault();

    /// <summary>
    ///     Gets the settings of the <c>relaxed</c> preset.
    /// </summary>
    public static YamlLintSettings Relaxed { get; } = CreateRelaxed(Default);

    /// <summary>
    ///     Finds a preset by its name.
    /// </summary>
    /// <param name="name">The name; compared case-sensitively. Must not be <see langword="null"/>.</param>
    /// <returns>The preset, or <see langword="null"/> when the name is neither <c>default</c> nor <c>relaxed</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="name"/> is <see langword="null"/>.</exception>
    public static YamlLintSettings? Find(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return name switch
        {
            DefaultName => Default,
            RelaxedName => Relaxed,
            _ => null
        };
    }

    /// <summary>
    ///     Builds the <c>default</c> preset.
    /// </summary>
    /// <returns>The settings.</returns>
    private static YamlLintSettings CreateDefault()
    {
        // Rules that are enabled at error level
        string[] errors =
        [
            "anchors", "braces", "brackets", "colons", "commas", "empty-lines", "hyphens", "indentation",
            "key-duplicates", "line-length", "new-line-at-end-of-file", "new-lines", "trailing-spaces"
        ];

        // Rules that are enabled but only warn
        string[] warnings = ["comments", "comments-indentation", "document-start", "truthy"];

        // Everything else stays disabled: document-end, empty-values, float-values, key-ordering,
        // octal-values, and quoted-strings
        var settings = new YamlLintSettings();
        foreach (var id in errors)
        {
            settings = settings.WithRule(id, RuleSettings.Enable());
        }

        foreach (var id in warnings)
        {
            settings = settings.WithRule(id, RuleSettings.Enable(RuleLevel.Warning));
        }

        return settings;
    }

    /// <summary>
    ///     Builds the <c>relaxed</c> preset on top of the default preset.
    /// </summary>
    /// <param name="baseSettings">The default preset. Must not be <see langword="null"/>.</param>
    /// <returns>The settings.</returns>
    private static YamlLintSettings CreateRelaxed(YamlLintSettings baseSettings) => baseSettings
        .WithRule("braces", RuleSettings.Enable(RuleLevel.Warning, ("max-spaces-inside", OptionValue.Integer(1))))
        .WithRule("brackets", RuleSettings.Enable(RuleLevel.Warning, ("max-spaces-inside", OptionValue.Integer(1))))
        .WithRule("colons", RuleSettings.Enable(RuleLevel.Warning))
        .WithRule("commas", RuleSettings.Enable(RuleLevel.Warning))
        .WithRule("comments", RuleSettings.Disable())
        .WithRule("comments-indentation", RuleSettings.Disable())
        .WithRule("document-start", RuleSettings.Disable())
        .WithRule("empty-lines", RuleSettings.Enable(RuleLevel.Warning))
        .WithRule("hyphens", RuleSettings.Enable(RuleLevel.Warning))
        .WithRule("indentation", RuleSettings.Enable(RuleLevel.Warning, ("indent-sequences", OptionValue.Text("consistent"))))
        .WithRule("line-length", RuleSettings.Enable(RuleLevel.Warning, ("allow-non-breakable-inline-mappings", OptionValue.Boolean(true))))
        .WithRule("truthy", RuleSettings.Disable());
}
