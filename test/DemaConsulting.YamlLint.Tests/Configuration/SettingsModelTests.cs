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

using DemaConsulting.YamlLint.Configuration;
using DemaConsulting.YamlLint.FileSelection;
using DemaConsulting.YamlLint.Rules;

namespace DemaConsulting.YamlLint.Tests.Configuration;

/// <summary>
///     Unit tests for the settings model: <see cref="YamlLintSettings"/>, <see cref="RuleSettings"/>, the
///     built-in presets, and the overlay that applies a configuration on top of the one it extends.
/// </summary>
public class SettingsModelTests
{
    /// <summary>
    ///     The rules that the default preset enables at error level.
    /// </summary>
    private static readonly string[] DefaultErrorRules =
    [
        "anchors", "braces", "brackets", "colons", "commas", "empty-lines", "hyphens", "indentation",
        "key-duplicates", "line-length", "new-line-at-end-of-file", "new-lines", "trailing-spaces"
    ];

    /// <summary>
    ///     The rules that the default preset enables at warning level.
    /// </summary>
    private static readonly string[] DefaultWarningRules = ["comments", "comments-indentation", "document-start", "truthy"];

    /// <summary>
    ///     The rules that the default preset leaves disabled.
    /// </summary>
    private static readonly string[] DefaultDisabledRules =
        ["document-end", "empty-values", "float-values", "key-ordering", "octal-values", "quoted-strings"];

    /// <summary>
    ///     Builds a layer that says something about one rule only.
    /// </summary>
    /// <param name="id">The rule name.</param>
    /// <param name="rule">What the layer says about the rule.</param>
    /// <returns>The layer.</returns>
    private static ConfigLayer LayerOf(string id, RuleOverride rule) =>
        new(null, null, null, new Dictionary<string, RuleOverride> { [id] = rule });

    /// <summary>
    ///     Validates that the default preset matches the documented table of enabled rules and levels.
    /// </summary>
    [Fact]
    public void YamlLintSettings_Default_RulesMatchDocumentedTable()
    {
        // Arrange: the preset
        var settings = YamlLintSettings.Default;

        // Act: classify every rule
        var errors = RuleCatalog.RuleIds.Where(id => settings.GetRule(id) is { Enabled: true, Level: RuleLevel.Error }).ToArray();
        var warnings = RuleCatalog.RuleIds.Where(id => settings.GetRule(id) is { Enabled: true, Level: RuleLevel.Warning }).ToArray();
        var disabled = RuleCatalog.RuleIds.Where(id => !settings.GetRule(id).Enabled).ToArray();

        // Assert: the three groups are exactly the documented ones, and no rule sets an option
        Assert.Equal(DefaultErrorRules.Order(StringComparer.Ordinal), errors);
        Assert.Equal(DefaultWarningRules.Order(StringComparer.Ordinal), warnings);
        Assert.Equal(DefaultDisabledRules.Order(StringComparer.Ordinal), disabled);
        Assert.All(settings.Rules.Values, rule => Assert.Empty(rule.Options));
    }

    /// <summary>
    ///     Validates that the default preset uses yamllint's file patterns and ignores nothing.
    /// </summary>
    [Fact]
    public void YamlLintSettings_Default_UsesYamllintFilePatternsAndNoIgnore()
    {
        // Arrange and act: the preset
        var settings = YamlLintSettings.Default;

        // Assert: the documented patterns, no ignore set, no locale
        Assert.Equal(["*.yaml", "*.yml", ".yamllint"], settings.YamlFiles);
        Assert.Null(settings.Ignore);
        Assert.Null(settings.Locale);
    }

    /// <summary>
    ///     Validates that the relaxed preset changes exactly the documented rules.
    /// </summary>
    [Fact]
    public void YamlLintSettings_Relaxed_MatchesDocumentedTable()
    {
        // Arrange: the presets
        var relaxed = YamlLintSettings.Relaxed;

        // Act and assert: warning levels and options of the rules that relaxed adjusts
        Assert.Equal(RuleLevel.Warning, relaxed.GetRule("braces").Level);
        Assert.Equal(OptionValue.Integer(1), relaxed.GetRule("braces").Options["max-spaces-inside"]);
        Assert.Equal(RuleLevel.Warning, relaxed.GetRule("brackets").Level);
        Assert.Equal(OptionValue.Integer(1), relaxed.GetRule("brackets").Options["max-spaces-inside"]);
        Assert.Equal(RuleLevel.Warning, relaxed.GetRule("colons").Level);
        Assert.Equal(RuleLevel.Warning, relaxed.GetRule("commas").Level);
        Assert.Equal(RuleLevel.Warning, relaxed.GetRule("empty-lines").Level);
        Assert.Equal(RuleLevel.Warning, relaxed.GetRule("hyphens").Level);
        Assert.Equal(RuleLevel.Warning, relaxed.GetRule("indentation").Level);
        Assert.Equal(OptionValue.Text("consistent"), relaxed.GetRule("indentation").Options["indent-sequences"]);
        Assert.Equal(RuleLevel.Warning, relaxed.GetRule("line-length").Level);
        Assert.Equal(OptionValue.Boolean(true), relaxed.GetRule("line-length").Options["allow-non-breakable-inline-mappings"]);

        // Assert: the rules that relaxed disables
        Assert.All(
            new[] { "comments", "comments-indentation", "document-start", "truthy" },
            id => Assert.False(relaxed.GetRule(id).Enabled));
    }

    /// <summary>
    ///     Validates that the relaxed preset keeps the rules that it does not mention as the default preset
    ///     has them.
    /// </summary>
    [Fact]
    public void YamlLintSettings_Relaxed_KeepsDefaultForOtherRules()
    {
        // Arrange: the presets
        var relaxed = YamlLintSettings.Relaxed;
        var unchanged = new[] { "anchors", "key-duplicates", "new-line-at-end-of-file", "new-lines", "trailing-spaces", "document-end", "key-ordering" };

        // Act and assert: each of those rules is the same object as in the default preset
        Assert.All(unchanged, id => Assert.Equal(YamlLintSettings.Default.GetRule(id), relaxed.GetRule(id)));
        Assert.NotEqual(YamlLintSettings.Default.GetRule("line-length"), relaxed.GetRule("line-length"));
    }

    /// <summary>
    ///     Validates that every option that the presets set is accepted by the rule it belongs to, so that
    ///     the presets can never be rejected by the rule validation of the loader.
    /// </summary>
    /// <param name="preset">The preset name.</param>
    [Theory]
    [InlineData("default")]
    [InlineData("relaxed")]
    public void YamlLintSettings_Presets_OptionsAreAcceptedByRules(string preset)
    {
        // Arrange: a preset
        var settings = preset == "default" ? YamlLintSettings.Default : YamlLintSettings.Relaxed;

        // Act: create each rule from its explicit options
        var problems = RuleCatalog.RuleIds
            .SelectMany(id => RuleCatalog.Create(id, settings.GetRule(id).Options).Problems)
            .ToArray();

        // Assert: no rule reports a problem
        Assert.Empty(problems);
    }

    /// <summary>
    ///     Validates that the two presets differ and that each holds all 23 rules.
    /// </summary>
    [Fact]
    public void YamlLintSettings_Presets_HoldAllRulesAndDiffer()
    {
        // Arrange and act: the presets
        var settings = new[] { YamlLintSettings.Default, YamlLintSettings.Relaxed };

        // Assert: 23 rules each, in catalog order, and the presets differ
        Assert.All(settings, s => Assert.Equal(RuleCatalog.RuleIds, s.Rules.Keys));
        Assert.Equal(23, YamlLintSettings.Default.Rules.Count);
        Assert.NotEqual(YamlLintSettings.Default.Rules["braces"], YamlLintSettings.Relaxed.Rules["braces"]);
    }

    /// <summary>
    ///     Validates that a new settings object enables no rule, like a configuration that extends nothing.
    /// </summary>
    [Fact]
    public void YamlLintSettings_New_EnablesNoRuleAndUsesDefaultFilePatterns()
    {
        // Arrange and act: new settings
        var settings = new YamlLintSettings();

        // Assert: 23 disabled rules and the default file patterns
        Assert.Equal(23, settings.Rules.Count);
        Assert.All(settings.Rules.Values, rule => Assert.False(rule.Enabled));
        Assert.Equal(["*.yaml", "*.yml", ".yamllint"], settings.YamlFiles);
    }

    /// <summary>
    ///     Validates that WithRule returns changed settings and leaves the original unchanged.
    /// </summary>
    [Fact]
    public void YamlLintSettings_WithRule_ReplacesOneRuleAndKeepsOriginal()
    {
        // Arrange: the default preset and new settings for one rule
        var original = YamlLintSettings.Default;
        var changed = RuleSettings.Enable(RuleLevel.Warning, ("max", OptionValue.Integer(120)));

        // Act: replace the rule
        var result = original.WithRule("line-length", changed);

        // Assert: the result has the change, the original and the other rules do not
        Assert.Same(changed, result.GetRule("line-length"));
        Assert.NotSame(changed, original.GetRule("line-length"));
        Assert.Equal(original.GetRule("braces"), result.GetRule("braces"));
        Assert.Equal(RuleLevel.Error, original.GetRule("line-length").Level);
    }

    /// <summary>
    ///     Validates that the rule access methods reject a name that yamllint does not define.
    /// </summary>
    [Fact]
    public void YamlLintSettings_RuleAccess_UnknownId_ThrowsArgumentException()
    {
        // Arrange: the default preset
        var settings = YamlLintSettings.Default;

        // Act and assert: both methods reject the name, and null is rejected as such
        Assert.Throws<ArgumentException>(() => settings.GetRule("no-such-rule"));
        Assert.Throws<ArgumentException>(() => settings.WithRule("no-such-rule", RuleSettings.Disable()));
        Assert.Throws<ArgumentNullException>(() => settings.GetRule(null!));
        Assert.Throws<ArgumentNullException>(() => settings.WithRule("braces", null!));
    }

    /// <summary>
    ///     Validates that WithRules maps every rule once, in catalog order.
    /// </summary>
    [Fact]
    public void YamlLintSettings_WithRules_MapsEveryRuleInCatalogOrder()
    {
        // Arrange: a map that downgrades every enabled rule to a warning and records the order
        var visited = new List<string>();

        // Act: apply it to the default preset
        var result = YamlLintSettings.Default.WithRules((id, rule) =>
        {
            visited.Add(id);
            return rule.Enabled ? rule with { Level = RuleLevel.Warning } : rule;
        });

        // Assert: all rules were visited in order and the enabled ones are warnings
        Assert.Equal(RuleCatalog.RuleIds, visited);
        Assert.All(result.Rules.Values.Where(r => r.Enabled), r => Assert.Equal(RuleLevel.Warning, r.Level));
        Assert.Equal(RuleLevel.Error, YamlLintSettings.Default.GetRule("trailing-spaces").Level);
        Assert.Throws<ArgumentNullException>(() => YamlLintSettings.Default.WithRules((_, _) => null!));
    }

    /// <summary>
    ///     Validates that assigning a partial rule dictionary fills in disabled rules and that an unknown
    ///     rule name is rejected.
    /// </summary>
    [Fact]
    public void YamlLintSettings_RulesInit_MissingRulesAreDisabledAndUnknownIsRejected()
    {
        // Arrange and act: settings with a single rule given
        var settings = new YamlLintSettings
        {
            Rules = new Dictionary<string, RuleSettings> { ["braces"] = RuleSettings.Enable() }
        };

        // Assert: braces is enabled, the other 22 are disabled, and an unknown name throws
        Assert.True(settings.GetRule("braces").Enabled);
        Assert.Equal(22, settings.Rules.Values.Count(r => !r.Enabled));
        Assert.Throws<ArgumentException>(() => new YamlLintSettings
        {
            Rules = new Dictionary<string, RuleSettings> { ["bogus"] = RuleSettings.Enable() }
        });
    }

    /// <summary>
    ///     Validates that the collections that are assigned are copied, so that the settings stay immutable.
    /// </summary>
    [Fact]
    public void YamlLintSettings_Immutable_AssignedCollectionsAreCopied()
    {
        // Arrange: mutable collections that are assigned to the settings
        var patterns = new List<string> { "*.yaml" };
        var rules = new Dictionary<string, RuleSettings> { ["braces"] = RuleSettings.Enable() };
        var options = new Dictionary<string, OptionValue> { ["max"] = OptionValue.Integer(80) };
        var settings = new YamlLintSettings { YamlFiles = patterns, Rules = rules };
        var rule = new RuleSettings { Enabled = true, Options = options };

        // Act: change the collections after the assignment
        patterns.Add("*.yml");
        rules["braces"] = RuleSettings.Disable();
        options["max"] = OptionValue.Integer(1);

        // Assert: the settings did not change
        Assert.Equal(["*.yaml"], settings.YamlFiles);
        Assert.True(settings.GetRule("braces").Enabled);
        Assert.Equal(OptionValue.Integer(80), rule.Options["max"]);
        Assert.Throws<ArgumentNullException>(() => new YamlLintSettings { YamlFiles = null! });
        Assert.Throws<ArgumentNullException>(() => new YamlLintSettings { YamlFiles = [null!] });
    }

    /// <summary>
    ///     Validates that the file patterns of the settings, including those of the shared presets, cannot be
    ///     changed by casting the returned list to a mutable collection.
    /// </summary>
    [Fact]
    public void YamlLintSettings_YamlFiles_CastToMutableCollection_CannotChangeSettings()
    {
        // Arrange: the settings of a new instance, an assigned list, and the shared presets
        var assigned = new YamlLintSettings { YamlFiles = ["*.yaml"] };
        var all = new[] { new YamlLintSettings(), assigned, YamlLintSettings.Default, YamlLintSettings.Relaxed };

        foreach (var settings in all)
        {
            // Act: try to change the list through every mutable interface it offers
            Assert.IsNotType<string[]>(settings.YamlFiles);
            var asList = Assert.IsType<IList<string>>(settings.YamlFiles, exactMatch: false);
            Assert.True(asList.IsReadOnly);
            Assert.Throws<NotSupportedException>(() => asList[0] = "changed");
        }

        // Assert: neither the instances nor the shared defaults changed
        Assert.Equal(["*.yaml"], assigned.YamlFiles);
        Assert.Equal(["*.yaml", "*.yml", ".yamllint"], new YamlLintSettings().YamlFiles);
        Assert.Equal(["*.yaml", "*.yml", ".yamllint"], YamlLintSettings.Default.YamlFiles);
    }

    /// <summary>
    ///     Validates the factories of the rule settings and their handling of missing options.
    /// </summary>
    [Fact]
    public void RuleSettings_Factories_BuildEnabledAndDisabledSettings()
    {
        // Arrange and act: the factories, with a repeated option name where the last one must win
        var enabled = RuleSettings.Enable(
            RuleLevel.Warning,
            ("max", OptionValue.Integer(1)),
            ("max", OptionValue.Integer(2)));
        var plain = RuleSettings.Enable();
        var disabled = RuleSettings.Disable();

        // Assert: level, options, and defaults
        Assert.True(enabled.Enabled);
        Assert.Equal(RuleLevel.Warning, enabled.Level);
        Assert.Equal(OptionValue.Integer(2), enabled.Options["max"]);
        Assert.True(plain.Enabled);
        Assert.Equal(RuleLevel.Error, plain.Level);
        Assert.Empty(plain.Options);
        Assert.False(disabled.Enabled);
        Assert.Null(disabled.Ignore);
        Assert.Empty(new RuleSettings { Options = null! }.Options);
        Assert.Throws<ArgumentNullException>(() => RuleSettings.Enable(RuleLevel.Error, ("x", null!)));
    }

    /// <summary>
    ///     Validates that the options that are assigned directly are validated like those of
    ///     <see cref="RuleSettings.Enable"/>: a missing name or value is rejected at the assignment instead of
    ///     failing later.
    /// </summary>
    [Fact]
    public void RuleSettings_Options_NullNameOrValue_IsRejectedOnAssignment()
    {
        // Arrange: option dictionaries with a null value and with a null name
        var nullValue = new Dictionary<string, OptionValue> { ["max"] = null! };
        var nullName = new NullKeyDictionary(OptionValue.Integer(1));
        var valid = new Dictionary<string, OptionValue> { ["max"] = OptionValue.Integer(1) };

        // Act and assert: both are rejected where they are assigned, and a valid dictionary is copied
        Assert.Throws<ArgumentNullException>(() => new RuleSettings { Options = nullValue });
        Assert.Throws<ArgumentNullException>(() => new RuleSettings { Options = nullName });
        Assert.Equal(OptionValue.Integer(1), new RuleSettings { Options = valid }.Options["max"]);
    }

    /// <summary>
    ///     A read-only dictionary with one entry whose name is <see langword="null"/>, which a
    ///     <see cref="Dictionary{TKey, TValue}"/> cannot hold.
    /// </summary>
    /// <param name="value">The value of the single entry.</param>
    private sealed class NullKeyDictionary(OptionValue value) : IReadOnlyDictionary<string, OptionValue>
    {
        /// <inheritdoc />
        public int Count => 1;

        /// <inheritdoc />
        public IEnumerable<string> Keys => [null!];

        /// <inheritdoc />
        public IEnumerable<OptionValue> Values => [value];

        /// <inheritdoc />
        public OptionValue this[string key] => value;

        /// <inheritdoc />
        public bool ContainsKey(string key) => true;

        /// <inheritdoc />
        public bool TryGetValue(string key, out OptionValue result)
        {
            result = value;
            return true;
        }

        /// <inheritdoc />
        public IEnumerator<KeyValuePair<string, OptionValue>> GetEnumerator()
        {
            yield return new KeyValuePair<string, OptionValue>(null!, value);
        }

        /// <inheritdoc />
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    /// <summary>
    ///     Validates that an overlay that disables a rule replaces everything the base said about it.
    /// </summary>
    [Fact]
    public void SettingsOverlay_Apply_DisableReplacesBaseRule()
    {
        // Arrange: a base with an enabled rule that has an option and an ignore set
        var baseSettings = new YamlLintSettings().WithRule(
            "line-length",
            RuleSettings.Enable(RuleLevel.Warning, ("max", OptionValue.Integer(100))) with { Ignore = IgnorePatternSet.Parse("a") });

        // Act: apply a layer that disables the rule
        var result = SettingsOverlay.Apply(
            baseSettings,
            LayerOf("line-length", new RuleOverride(false, null, new Dictionary<string, OptionValue>(), null)));

        // Assert: the rule is disabled and carries nothing
        Assert.Equal(RuleSettings.Disable(), result.GetRule("line-length"));
    }

    /// <summary>
    ///     Validates that enabling a rule that the base already enabled keeps its level and options.
    /// </summary>
    [Fact]
    public void SettingsOverlay_Apply_EnableKeepsBaseLevelAndOptions()
    {
        // Arrange: a base warning rule with an option
        var baseRule = RuleSettings.Enable(RuleLevel.Warning, ("max", OptionValue.Integer(100)));
        var baseSettings = new YamlLintSettings().WithRule("line-length", baseRule);

        // Act: apply a layer that says only "enable"
        var result = SettingsOverlay.Apply(
            baseSettings,
            LayerOf("line-length", new RuleOverride(true, null, new Dictionary<string, OptionValue>(), null)));

        // Assert: nothing changed
        Assert.Equal(RuleLevel.Warning, result.GetRule("line-length").Level);
        Assert.Equal(OptionValue.Integer(100), result.GetRule("line-length").Options["max"]);
    }

    /// <summary>
    ///     Validates that a mapping merges the options one by one, replaces only the level that it states, and
    ///     replaces the ignore set only when it gives one.
    /// </summary>
    [Fact]
    public void SettingsOverlay_Apply_MappingMergesOptionsAndReplacesStatedParts()
    {
        // Arrange: a base rule with two options and an ignore set
        var baseIgnore = IgnorePatternSet.Parse("base");
        var baseSettings = new YamlLintSettings().WithRule(
            "line-length",
            RuleSettings.Enable(
                RuleLevel.Warning,
                ("max", OptionValue.Integer(100)),
                ("allow-non-breakable-words", OptionValue.Boolean(false))) with
            { Ignore = baseIgnore });
        var options = new Dictionary<string, OptionValue> { ["max"] = OptionValue.Integer(120) };

        // Act: a mapping that sets one option and no level and no ignore
        var result = SettingsOverlay.Apply(baseSettings, LayerOf("line-length", new RuleOverride(true, null, options, null)));

        // Assert: the stated option wins, the other is inherited, the level and ignore are inherited
        var rule = result.GetRule("line-length");
        Assert.Equal(OptionValue.Integer(120), rule.Options["max"]);
        Assert.Equal(OptionValue.Boolean(false), rule.Options["allow-non-breakable-words"]);
        Assert.Equal(RuleLevel.Warning, rule.Level);
        Assert.Same(baseIgnore, rule.Ignore);

        // Act: a mapping that states a level and an ignore set
        var ignore = IgnorePatternSet.Parse("child");
        var second = SettingsOverlay.Apply(
            baseSettings,
            LayerOf("line-length", new RuleOverride(true, RuleLevel.Error, new Dictionary<string, OptionValue>(), ignore)));

        // Assert: the level and the ignore set are replaced
        Assert.Equal(RuleLevel.Error, second.GetRule("line-length").Level);
        Assert.Same(ignore, second.GetRule("line-length").Ignore);
    }

    /// <summary>
    ///     Validates that a rule that the base had disabled starts again from the defaults.
    /// </summary>
    [Fact]
    public void SettingsOverlay_Apply_BaseDisabledRule_StartsFresh()
    {
        // Arrange: relaxed disables comments
        var options = new Dictionary<string, OptionValue> { ["min-spaces-from-content"] = OptionValue.Integer(2) };

        // Act: a layer that enables the rule with an option and no level
        var result = SettingsOverlay.Apply(
            YamlLintSettings.Relaxed,
            LayerOf("comments", new RuleOverride(true, null, options, null)));

        // Assert: the rule is enabled at the default error level with only the stated option
        var rule = result.GetRule("comments");
        Assert.True(rule.Enabled);
        Assert.Equal(RuleLevel.Error, rule.Level);
        Assert.Equal(OptionValue.Integer(2), Assert.Single(rule.Options).Value);
    }

    /// <summary>
    ///     Validates that the top-level values that a layer states replace the base and that absent ones are
    ///     inherited.
    /// </summary>
    [Fact]
    public void SettingsOverlay_Apply_TopLevelValuesReplaceWhenStatedAndInheritOtherwise()
    {
        // Arrange: a base with an ignore set, file patterns, and a locale
        var baseIgnore = IgnorePatternSet.Parse("base");
        var baseSettings = new YamlLintSettings { Ignore = baseIgnore, YamlFiles = ["*.base"], Locale = "en_US.UTF-8" };

        // Act: an empty layer, then a layer that states all three
        var inherited = SettingsOverlay.Apply(baseSettings, new ConfigLayer(null, null, null, new Dictionary<string, RuleOverride>()));
        var childIgnore = IgnorePatternSet.Parse("child");
        var replaced = SettingsOverlay.Apply(
            baseSettings,
            new ConfigLayer(["*.child"], childIgnore, "C", new Dictionary<string, RuleOverride>()));

        // Assert: the empty layer inherits, the full layer replaces
        Assert.Same(baseIgnore, inherited.Ignore);
        Assert.Equal(["*.base"], inherited.YamlFiles);
        Assert.Equal("en_US.UTF-8", inherited.Locale);
        Assert.Same(childIgnore, replaced.Ignore);
        Assert.Equal(["*.child"], replaced.YamlFiles);
        Assert.Equal("C", replaced.Locale);
    }
}
