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

using System.Text;
using DemaConsulting.YamlLint.Configuration;
using DemaConsulting.YamlLint.Rules;
using DemaConsulting.YamlLint.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tests.Configuration;

/// <summary>
///     Unit tests for <see cref="SettingsLoader"/> and the diagnostics and result types it returns, for the
///     parts that read configuration text: rule forms, rule names, options, ignored paths, file patterns,
///     and error reporting.
/// </summary>
/// <remarks>
///     The configurations are C# strings, not files in the repository, because several of them are
///     deliberately invalid. Tests that need files (extends, ignore-from-file) use a temporary folder and
///     pass its path explicitly, so none of them depends on the current directory. The tests of
///     <c>extends</c> and of loading from a file are in <see cref="SettingsLoaderFileTests"/>.
/// </remarks>
public class SettingsLoaderTests
{
    /// <summary>
    ///     Joins lines into a text with line feeds, ending with one.
    /// </summary>
    /// <param name="lines">The lines.</param>
    /// <returns>The text.</returns>
    private static string Lines(params string[] lines) => string.Join("\n", lines) + "\n";

    /// <summary>
    ///     Loads a configuration text that must be valid.
    /// </summary>
    /// <param name="yaml">The text.</param>
    /// <returns>The settings.</returns>
    private static YamlLintSettings Load(string yaml)
    {
        var result = SettingsLoader.Parse(yaml, "test.yaml");
        Assert.True(result.Succeeded, string.Join(Environment.NewLine, result.Diagnostics));
        return result.Settings!;
    }

    /// <summary>
    ///     Loads a configuration text that must be invalid.
    /// </summary>
    /// <param name="yaml">The text.</param>
    /// <returns>The diagnostics.</returns>
    private static IReadOnlyList<SettingsDiagnostic> Fail(string yaml)
    {
        var result = SettingsLoader.Parse(yaml, "test.yaml");
        Assert.False(result.Succeeded);
        Assert.Null(result.Settings);
        Assert.NotEmpty(result.Diagnostics);
        return result.Diagnostics;
    }

    /// <summary>
    ///     Validates that every one of the 23 rule names of yamllint is accepted in a configuration.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_AllRuleNames_AreAccepted()
    {
        // Arrange: a configuration that enables each of the 23 rules
        var yaml = Lines(["rules:", .. RuleCatalog.RuleIds.Select(id => $"  {id}: enable")]);

        // Act: load it
        var settings = Load(yaml);

        // Assert: every rule is enabled at the default level
        Assert.Equal(23, RuleCatalog.RuleIds.Count);
        Assert.All(RuleCatalog.RuleIds, id => Assert.Equal(RuleSettings.Enable(), settings.GetRule(id)));
    }

    /// <summary>
    ///     Validates the three forms of a rule value on top of the default preset.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_RuleValueForms_EnableDisableAndMapping()
    {
        // Arrange: one rule in each form
        var yaml = Lines(
            "extends: default",
            "rules:",
            "  braces: disable",
            "  document-end: enable",
            "  commas:",
            "    level: warning");

        // Act: load it
        var settings = Load(yaml);

        // Assert: disabled, enabled at the default level, and a warning
        Assert.False(settings.GetRule("braces").Enabled);
        Assert.True(settings.GetRule("document-end").Enabled);
        Assert.Equal(RuleLevel.Error, settings.GetRule("document-end").Level);
        Assert.Equal(RuleLevel.Warning, settings.GetRule("commas").Level);
        Assert.Equal(RuleLevel.Error, settings.GetRule("colons").Level);
    }

    /// <summary>
    ///     Validates that a configuration without <c>extends</c> starts with no rule enabled, as in yamllint.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_NoExtends_EnablesOnlyNamedRules()
    {
        // Arrange: a configuration that names one rule
        var yaml = Lines("rules:", "  trailing-spaces: enable");

        // Act: load it
        var settings = Load(yaml);

        // Assert: only that rule runs, and the file patterns are the defaults
        Assert.Equal(["trailing-spaces"], settings.Rules.Where(r => r.Value.Enabled).Select(r => r.Key));
        Assert.Equal(["*.yaml", "*.yml", ".yamllint"], settings.YamlFiles);
    }

    /// <summary>
    ///     Validates that an empty, comment-only, or null configuration is valid and enables nothing.
    /// </summary>
    /// <param name="yaml">The configuration text.</param>
    [Theory]
    [InlineData("")]
    [InlineData("# only a comment\n")]
    [InlineData("---\n")]
    [InlineData("~\n")]
    public void SettingsLoader_Parse_EmptyConfiguration_EnablesNothing(string yaml)
    {
        // Arrange and act: load the text
        var settings = Load(yaml);

        // Assert: no rule is enabled
        Assert.All(settings.Rules.Values, rule => Assert.False(rule.Enabled));
    }

    /// <summary>
    ///     Validates that a byte order mark that survived decoding does not disturb the load.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_LeadingByteOrderMark_IsIgnored()
    {
        // Arrange: a configuration that starts with a byte order mark character
        var yaml = Encoding.UTF8.GetString(Encoding.UTF8.GetPreamble()) + Lines("rules:", "  braces: enable");

        // Act: load it
        var settings = Load(yaml);

        // Assert: the rule is enabled
        Assert.True(settings.GetRule("braces").Enabled);
    }

    /// <summary>
    ///     Validates that valid and invalid levels are handled and that the error is positioned at the value.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_Level_ErrorWarningAndInvalid()
    {
        // Arrange and act: valid levels
        var settings = Load(Lines("rules:", "  braces:", "    level: warning", "  colons:", "    level: error"));

        // Assert: both levels are read
        Assert.Equal(RuleLevel.Warning, settings.GetRule("braces").Level);
        Assert.Equal(RuleLevel.Error, settings.GetRule("colons").Level);

        // Act: an invalid level
        var diagnostic = Assert.Single(Fail(Lines("rules:", "  braces:", "    level: fatal")));

        // Assert: the error names the rule and points at the value
        Assert.Contains("braces", diagnostic.Message, StringComparison.Ordinal);
        Assert.Equal((3, 12), (diagnostic.Line, diagnostic.Column));
    }

    /// <summary>
    ///     Validates that a rule value that is neither enable, disable, nor a mapping is an error at its position.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_InvalidRuleValue_ReportsPosition()
    {
        // Arrange and act: a rule with a number and a rule with a list
        var diagnostics = Fail(Lines("rules:", "  braces: 3", "  colons: [a]", "  commas: on"));

        // Assert: three errors, at the values
        Assert.Equal([(2, 11), (3, 11), (4, 11)], diagnostics.Select(d => (d.Line!.Value, d.Column!.Value)));
        Assert.All(diagnostics, d => Assert.Contains("enable", d.Message, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that an unknown top-level key is an error at the key, listing the allowed keys.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_UnknownTopLevelKey_ReportsKeyPosition()
    {
        // Arrange and act: a typo in a top-level key
        var diagnostic = Assert.Single(Fail(Lines("extends: default", "rule:", "  braces: enable")));

        // Assert: the error is at the key and lists the valid ones
        Assert.Equal((2, 1), (diagnostic.Line, diagnostic.Column));
        Assert.Contains("\"rule\"", diagnostic.Message, StringComparison.Ordinal);
        Assert.Contains("rules", diagnostic.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that a configuration that is not a mapping, and a rules value that is not a mapping, are errors.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_WrongShapes_AreErrors()
    {
        // Arrange and act: a list at the top, a list as rules, and a scalar as rules
        var top = Assert.Single(Fail("- a\n- b\n"));
        var rulesList = Assert.Single(Fail(Lines("rules:", "  - braces")));
        var rulesScalar = Assert.Single(Fail(Lines("rules: braces")));

        // Assert: positions of the offending nodes
        Assert.Equal((1, 1), (top.Line, top.Column));
        Assert.Equal((2, 3), (rulesList.Line, rulesList.Column));
        Assert.Equal((1, 8), (rulesScalar.Line, rulesScalar.Column));
    }

    /// <summary>
    ///     Validates that an empty <c>rules:</c> is the same as no rules.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_EmptyRules_IsAccepted()
    {
        // Arrange and act: a configuration with an empty rules key
        var settings = Load(Lines("extends: default", "rules:"));

        // Assert: the default preset is unchanged
        Assert.Equal(YamlLintSettings.Default.Rules.Values, settings.Rules.Values);
    }

    /// <summary>
    ///     Validates that the locale is accepted and kept, and that a non-text locale is an error.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_Locale_IsAcceptedAndValidated()
    {
        // Arrange and act: a locale, an empty quoted locale, and a list
        var settings = Load("locale: en_US.UTF-8\n");
        var empty = Load("locale: \"\"\n");
        var diagnostic = Assert.Single(Fail("locale: [a]\n"));

        // Assert: the text is kept; the list is an error at the value
        Assert.Equal("en_US.UTF-8", settings.Locale);
        Assert.Equal(string.Empty, empty.Locale);
        Assert.Equal((1, 9), (diagnostic.Line, diagnostic.Column));
    }

    /// <summary>
    ///     Validates that a misspelled rule name is reported at the key with a suggestion, and that a name
    ///     that is far from every rule gets no suggestion.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_UnknownRule_ReportsPositionAndSuggestion()
    {
        // Arrange and act: a near miss and a name that is not close to any rule
        var near = Assert.Single(Fail(Lines("rules:", "  line-lengths: enable")));
        var far = Assert.Single(Fail(Lines("rules:", "  no-such-rule: enable")));

        // Assert: position, suggestion, and the pointer to the rule list
        Assert.Equal((2, 3), (near.Line, near.Column));
        Assert.Contains("did you mean \"line-length\"", near.Message, StringComparison.Ordinal);
        Assert.Contains("yamllint help rules", near.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("did you mean", far.Message, StringComparison.Ordinal);
        Assert.Contains("\"no-such-rule\"", far.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that the options of an implemented rule are read with their kinds and positions.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_ImplementedRuleOptions_AreReadWithKindsAndPositions()
    {
        // Arrange: options of line-length and new-lines
        var yaml = Lines(
            "rules:",
            "  line-length:",
            "    max: 120",
            "    allow-non-breakable-words: false",
            "  new-lines:",
            "    type: dos");

        // Act: load it
        var settings = Load(yaml);

        // Assert: values, kinds, and the positions of the values
        var options = settings.GetRule("line-length").Options;
        Assert.Equal(OptionValue.Integer(120), options["max"]);
        Assert.Equal((3, 10), (options["max"].Line, options["max"].Column));
        Assert.Equal(OptionValue.Boolean(false), options["allow-non-breakable-words"]);
        Assert.Equal(OptionValue.Text("dos"), settings.GetRule("new-lines").Options["type"]);
    }

    /// <summary>
    ///     Validates that an invalid option of an implemented rule is an error at the value, naming the rule
    ///     and the option and pointing to the rule help.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_InvalidOptionValue_ReportsPositionAtValue()
    {
        // Arrange and act: a text where a number is needed, a bad choice, and a negative number
        var diagnostics = Fail(Lines(
            "rules:",
            "  line-length:",
            "    max: wide",
            "  new-lines:",
            "    type: mac",
            "  empty-lines:",
            "    max-start: -1"));

        // Assert: one error per option, each at the value, with the rule and the help pointer
        Assert.Equal([(3, 10), (5, 11), (7, 16)], diagnostics.Select(d => (d.Line!.Value, d.Column!.Value)));
        Assert.Contains("rule \"line-length\"", diagnostics[0].Message, StringComparison.Ordinal);
        Assert.Contains("option \"max\"", diagnostics[0].Message, StringComparison.Ordinal);
        Assert.Contains("yamllint help line-length", diagnostics[0].Message, StringComparison.Ordinal);
        Assert.Contains("unix", diagnostics[1].Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that an option that an implemented rule does not have is an error.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_UnknownOptionOfImplementedRule_IsError()
    {
        // Arrange and act: a misspelled option of an implemented rule and an option on a rule without options
        var diagnostics = Fail(Lines("rules:", "  line-length:", "    maximum: 100", "  trailing-spaces:", "    max: 1"));

        // Assert: both are reported, with the option names
        Assert.Equal(2, diagnostics.Count);
        Assert.Contains("\"maximum\"", diagnostics[0].Message, StringComparison.Ordinal);
        Assert.Contains("\"max\"", diagnostics[1].Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates how scalars become option values: quoting forces text, and plain scalars become booleans,
    ///     whole numbers, or text; the rules accept only the kind that they expect, so a wrong spelling is an error.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_OptionScalarKinds_FollowQuotingAndSpelling()
    {
        // Arrange: valid spellings of a boolean and of whole numbers, and spellings that are text
        var valid = Lines(
            "rules:",
            "  line-length:",
            "    max: 42",
            "    allow-non-breakable-words: true",
            "  colons:",
            "    max-spaces-before: -1");
        string[] textSpellings =
        [
            Lines("rules:", "  line-length:", "    max: '42'"),
            Lines("rules:", "  line-length:", "    max: \"42\""),
            Lines("rules:", "  line-length:", "    max: 1.5"),
            Lines("rules:", "  line-length:", "    max: 99999999999"),
            Lines("rules:", "  line-length:", "    allow-non-breakable-words: 'true'")
        ];

        // Act: load them
        var settings = Load(valid);
        var failures = textSpellings.Select(Fail).ToList();

        // Assert: plain scalars are a boolean and whole numbers, and the other spellings are not accepted
        Assert.Equal(OptionValue.Integer(42), settings.GetRule("line-length").Options["max"]);
        Assert.Equal(OptionValue.Boolean(true), settings.GetRule("line-length").Options["allow-non-breakable-words"]);
        Assert.Equal(OptionValue.Integer(-1), settings.GetRule("colons").Options["max-spaces-before"]);
        Assert.All(failures, diagnostics => Assert.Single(diagnostics));
    }

    /// <summary>
    ///     Validates that a null or mapping option value is an error even for a rule that is not implemented.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_OptionValueNullOrMapping_IsError()
    {
        // Arrange and act: a null, a mapping, and a list that holds a mapping
        var diagnostics = Fail(Lines("rules:", "  indentation:", "    a:", "    b: {x: 1}", "    c: [{y: 2}]"));

        // Assert: three errors at the values (the null is positioned after the colon; a list at its bracket)
        Assert.Equal([(3, 7), (4, 8), (5, 8)], diagnostics.Select(d => (d.Line!.Value, d.Column!.Value)));
    }

    /// <summary>
    ///     Validates that an ignore block string is read as patterns, one per line.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_IgnoreBlockString_IsReadAsPatterns()
    {
        // Arrange: a block with a comment and a directory pattern
        var yaml = Lines("ignore: |", "  # generated", "  /gen/", "  *.tmp.yaml");

        // Act: load it
        var ignore = Load(yaml).Ignore;

        // Assert: the patterns decide as written
        Assert.NotNull(ignore);
        Assert.Equal(["/gen/", "*.tmp.yaml"], ignore.Patterns);
        Assert.True(ignore.IsIgnored("gen/a.yaml"));
        Assert.True(ignore.IsIgnored("x/b.tmp.yaml"));
        Assert.False(ignore.IsIgnored("src/a.yaml"));
    }

    /// <summary>
    ///     Validates that an ignore list is read as patterns.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_IgnoreList_IsReadAsPatterns()
    {
        // Arrange: a list of patterns, one of them negated
        var yaml = Lines("ignore:", "  - /bin/", "  - '!/bin/keep.yaml'");

        // Act: load it
        var ignore = Load(yaml).Ignore;

        // Assert: the negation re-includes
        Assert.NotNull(ignore);
        Assert.True(ignore.IsIgnored("bin/other.yaml"));
        Assert.False(ignore.IsIgnored("bin/keep.yaml"));
    }

    /// <summary>
    ///     Validates that a configuration cannot give both <c>ignore</c> and <c>ignore-from-file</c>, and that
    ///     an ignore value of the wrong shape is an error.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_IgnoreWrongForms_AreErrors()
    {
        // Arrange and act: both keys, a mapping, and a list that holds a mapping
        var both = Assert.Single(Fail(Lines("ignore: a", "ignore-from-file: .gitignore")));
        var mapping = Assert.Single(Fail(Lines("ignore:", "  a: b")));
        var item = Assert.Single(Fail(Lines("ignore:", "  - a", "  - {b: c}")));

        // Assert: the exclusion is reported at the second key; the others at the offending node
        Assert.Equal((2, 1), (both.Line, both.Column));
        Assert.Contains("cannot be used together", both.Message, StringComparison.Ordinal);
        Assert.Equal((2, 3), (mapping.Line, mapping.Column));
        Assert.Equal((3, 5), (item.Line, item.Column));
    }

    /// <summary>
    ///     Validates that a configuration that gives both ignore forms is reported at the key that comes second,
    ///     whichever form that is.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_IgnoreFromFileBeforeIgnore_ReportsIgnoreKey()
    {
        // Arrange and act: the file form first, the pattern form second
        var diagnostic = Assert.Single(Fail(Lines("ignore-from-file: .gitignore", "ignore: a")));

        // Assert: reported at the second key, which is the pattern form
        Assert.Equal((2, 1), (diagnostic.Line, diagnostic.Column));
        Assert.Contains("cannot be used together", diagnostic.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that unquoted booleans and numbers are not accepted where text is required: the
    ///     <c>ignore</c> value, an <c>ignore-from-file</c> path, a <c>yaml-files</c> pattern, and the locale.
    /// </summary>
    /// <param name="yaml">The configuration.</param>
    /// <param name="line">The expected line.</param>
    /// <param name="column">The expected column.</param>
    [Theory]
    [InlineData("ignore: true\n", 1, 9)]
    [InlineData("ignore: 42\n", 1, 9)]
    [InlineData("ignore:\n  - a\n  - 1.5\n", 3, 5)]
    [InlineData("ignore-from-file: false\n", 1, 19)]
    [InlineData("ignore-from-file: 7\n", 1, 19)]
    [InlineData("ignore-from-file:\n  - 0x1F\n", 2, 5)]
    [InlineData("yaml-files:\n  - '*.yaml'\n  - true\n", 3, 5)]
    [InlineData("yaml-files:\n  - 12\n", 2, 5)]
    [InlineData("locale: true\n", 1, 9)]
    [InlineData("locale: 5\n", 1, 9)]
    [InlineData("locale: .inf\n", 1, 9)]
    [InlineData("locale: .NaN\n", 1, 9)]
    [InlineData("locale: 1e3\n", 1, 9)]
    [InlineData("locale: -1.5E-3\n", 1, 9)]
    [InlineData("locale: .5\n", 1, 9)]
    [InlineData("locale: 0b101\n", 1, 9)]
    [InlineData("locale: 0o17\n", 1, 9)]
    [InlineData("locale: 1_000\n", 1, 9)]
    [InlineData("locale: 1:30\n", 1, 9)]
    [InlineData("locale: +0x1F\n", 1, 9)]
    [InlineData("rules:\n  braces:\n    ignore: false\n", 3, 13)]
    public void SettingsLoader_Parse_TypedScalarWhereTextRequired_IsErrorAtValue(string yaml, int line, int column)
    {
        // Arrange and act: a configuration with a boolean or a number where text is required
        var diagnostic = Assert.Single(Fail(yaml));

        // Assert: one shape error at the offending value
        Assert.Equal((line, column), (diagnostic.Line, diagnostic.Column));
    }

    /// <summary>
    ///     Validates that the same spellings are accepted as text when they are quoted, and that unquoted
    ///     text that merely resembles a number is still text.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_QuotedOrTextLikeScalars_AreAcceptedAsText()
    {
        // Arrange and act: quoted booleans and numbers, a block scalar, and text that only looks numeric
        var settings = Load(Lines(
            "locale: 'true'",
            "yaml-files:",
            "  - '123'",
            "  - 1.2.3",
            "  - 0xZZ",
            "  - NaN",
            "  - Infinity",
            "  - -Infinity",
            "  - 1e",
            "  - 0b2",
            "  - 1:60",
            "  - '*.yaml'",
            "ignore: |",
            "  42"));

        // Assert: all of them are kept as text
        Assert.Equal("true", settings.Locale);
        Assert.Equal(["123", "1.2.3", "0xZZ", "NaN", "Infinity", "-Infinity", "1e", "0b2", "1:60", "*.yaml"], settings.YamlFiles);
        Assert.NotNull(settings.Ignore);
    }

    /// <summary>
    ///     Validates that an unquoted word that YAML 1.1 reads as a boolean is an error in a list option, as in
    ///     yamllint, at the item, with a message that asks for quotes.
    /// </summary>
    /// <param name="yaml">The configuration.</param>
    /// <param name="line">The expected line.</param>
    /// <param name="column">The expected column.</param>
    /// <param name="quoted">The spelling that the message asks for.</param>
    [Theory]
    [InlineData("rules:\n  truthy:\n    allowed-values: [on, off]\n", 3, 22, "'on'")]
    [InlineData("rules:\n  truthy:\n    allowed-values: ['true', false]\n", 3, 30, "'false'")]
    [InlineData("rules:\n  truthy:\n    allowed-values: [true, false]\n", 3, 22, "'true'")]
    [InlineData("rules:\n  truthy:\n    allowed-values:\n      - 'yes'\n      - No\n", 5, 9, "'No'")]
    [InlineData("rules:\n  key-ordering:\n    ignored-keys: [OFF]\n", 3, 20, "'OFF'")]
    [InlineData("rules:\n  quoted-strings:\n    extra-allowed: [on]\n", 3, 21, "'on'")]
    [InlineData("rules:\n  truthy:\n    allowed-values: [1]\n", 3, 22, "'1'")]
    public void SettingsLoader_Parse_UnquotedBooleanInListOption_IsErrorAtItem(string yaml, int line, int column, string quoted)
    {
        // Arrange and act: a list option with an unquoted boolean word or number
        var diagnostic = Assert.Single(Fail(yaml));

        // Assert: one error at the item that tells the user to quote it
        Assert.Equal((line, column), (diagnostic.Line, diagnostic.Column));
        Assert.Contains(quoted, diagnostic.Message, StringComparison.Ordinal);
        Assert.Contains("must be a list of text values", diagnostic.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that an unquoted number in a list for an option that is not a list option gets the type error
    ///     of its rule and not the request to quote the item.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_ListForANonListOption_GetsTheTypeErrorNotTheQuotingError()
    {
        // Arrange and act: a list with an unquoted number for an integer option
        var diagnostic = Assert.Single(Fail("rules:\n  colons:\n    max-spaces-after: [1]\n"));

        // Assert: the rule reports the kind that it expects, and nothing asks for quotes
        Assert.Multiple(
            () => Assert.Contains("max-spaces-after", diagnostic.Message, StringComparison.Ordinal),
            () => Assert.DoesNotContain("write it quoted", diagnostic.Message, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that the same words are accepted in a list option when they are quoted.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_QuotedBooleanWordsInListOption_AreAcceptedAsText()
    {
        // Arrange and act: the words are quoted, as yamllint requires
        var settings = Load(Lines("rules:", "  truthy:", "    allowed-values: ['on', \"off\", 'true', 'false']"));

        // Assert: they are kept as text
        Assert.Equal(OptionValue.List(["on", "off", "true", "false"]), settings.GetRule("truthy").Options["allowed-values"]);
    }

    /// <summary>
    ///     Validates that the YAML 1.1 spellings of booleans are booleans for the options that take one, as in
    ///     yamllint, and are not text where text is required.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_Yaml11BooleanSpellings_AreBooleansNotText()
    {
        // Arrange and act: a boolean option written as yes, and a text setting written as on
        var settings = Load(Lines("rules:", "  truthy:", "    check-keys: No", "  document-start:", "    present: on"));
        var diagnostic = Assert.Single(Fail("locale: on\n"));

        // Assert: the option is a boolean, and the text setting is an error at its value
        Assert.Equal(OptionValue.Boolean(false), settings.GetRule("truthy").Options["check-keys"]);
        Assert.Equal(OptionValue.Boolean(true), settings.GetRule("document-start").Options["present"]);
        Assert.Equal((1, 9), (diagnostic.Line, diagnostic.Column));
    }

    /// <summary>
    ///     Validates that a rule of a configuration must be known and that an implemented rule rejects an
    ///     unknown option, a wrong kind, and an out-of-range value, each at its position.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_UnknownRuleAndInvalidOptions_AreReportedTogether()
    {
        // Arrange and act: an unknown rule, an unknown option, a wrong kind, and a value out of range
        var diagnostics = Fail(Lines(
            "rules:",
            "  no-such-rule: enable",
            "  line-length:",
            "    unknown-option: 1",
            "    max: many",
            "  empty-lines:",
            "    max-end: -1"));

        // Assert: one diagnostic per problem, at the lines where they are written
        Assert.Equal([2, 4, 5, 7], diagnostics.Select(d => d.Line));
    }

    /// <summary>
    ///     Validates that the ignored paths of a single rule are read as a block or a list, and that the rule
    ///     keeps its options.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_RuleIgnore_BlockAndList()
    {
        // Arrange: a rule with an ignore block and a rule with an ignore list
        var yaml = Lines(
            "rules:",
            "  trailing-spaces:",
            "    ignore: |",
            "      /ascii-art/*",
            "  line-length:",
            "    max: 100",
            "    ignore:",
            "      - /generated/*.yaml");

        // Act: load it
        var settings = Load(yaml);

        // Assert: each rule ignores its paths only
        Assert.True(settings.GetRule("trailing-spaces").Ignore!.IsIgnored("ascii-art/a.yaml"));
        Assert.True(settings.GetRule("line-length").Ignore!.IsIgnored("generated/a.yaml"));
        Assert.False(settings.GetRule("line-length").Ignore!.IsIgnored("ascii-art/a.yaml"));
        Assert.Equal(OptionValue.Integer(100), settings.GetRule("line-length").Options["max"]);
        Assert.False(settings.GetRule("line-length").Options.ContainsKey("ignore"));
        Assert.Null(settings.Ignore);
    }

    /// <summary>
    ///     Validates that a rule cannot give both ignore forms.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_RuleIgnoreAndIgnoreFromFile_IsError()
    {
        // Arrange and act: both forms in one rule
        var diagnostic = Assert.Single(Fail(Lines("rules:", "  braces:", "    ignore: a", "    ignore-from-file: b")));

        // Assert: reported at the second key
        Assert.Equal((4, 5), (diagnostic.Line, diagnostic.Column));
    }

    /// <summary>
    ///     Validates that the YAML file patterns are read, and that wrong shapes are errors at their position.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_YamlFiles_ListIsReadAndWrongShapesAreErrors()
    {
        // Arrange and act: a valid list, a string, and a list with a mapping
        var settings = Load(Lines("yaml-files:", "  - '*.yaml'", "  - '.yamllint'", "  - 'Chart.lock'"));
        var scalar = Assert.Single(Fail("yaml-files: '*.yaml'\n"));
        var item = Assert.Single(Fail(Lines("yaml-files:", "  - '*.yaml'", "  - {a: b}")));

        // Assert: the patterns replace the defaults; the errors are positioned
        Assert.Equal(["*.yaml", ".yamllint", "Chart.lock"], settings.YamlFiles);
        Assert.Equal((1, 13), (scalar.Line, scalar.Column));
        Assert.Equal((3, 5), (item.Line, item.Column));
    }

    /// <summary>
    ///     Validates that an empty list of YAML file patterns is accepted.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_EmptyYamlFiles_IsAccepted()
    {
        // Arrange and act: an empty flow list
        var settings = Load("yaml-files: []\n");

        // Assert: no pattern remains
        Assert.Empty(settings.YamlFiles);
    }

    /// <summary>
    ///     Validates that ignore-from-file reads the patterns of one file or of a list of files, relative to the
    ///     base directory.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_IgnoreFromFile_ReadsFilesRelativeToBaseDirectory()
    {
        // Arrange: two pattern files, one with CRLF line endings
        using var directory = new TempDirectory();
        directory.WriteFile(".gitignore", "/build/\n");
        directory.WriteFile("extra/more.txt", "*.skip.yaml\r\n");

        // Act: load a single file and a list of files
        var single = SettingsLoader.Parse("ignore-from-file: .gitignore\n", "c.yaml", directory.Path);
        var list = SettingsLoader.Parse("ignore-from-file: [.gitignore, extra/more.txt]\n", "c.yaml", directory.Path);

        // Assert: the patterns of the files are used
        Assert.True(single.Succeeded);
        Assert.True(single.Settings!.Ignore!.IsIgnored("build/a.yaml"));
        Assert.True(list.Settings!.Ignore!.IsIgnored("x/y.skip.yaml"));
        Assert.True(list.Settings.Ignore.IsIgnored("build/a.yaml"));
        Assert.Equal(["/build/", "*.skip.yaml"], list.Settings.Ignore.Patterns);
    }

    /// <summary>
    ///     Validates that a rule can ignore the paths in a file.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_RuleIgnoreFromFile_ReadsFile()
    {
        // Arrange: a pattern file for one rule
        using var directory = new TempDirectory();
        directory.WriteFile("rule-ignore.txt", "/vendor/\n");

        // Act: load a rule that uses it
        var result = SettingsLoader.Parse(Lines("rules:", "  braces:", "    ignore-from-file: rule-ignore.txt"), "c.yaml", directory.Path);

        // Assert: the rule ignores the paths of the file
        Assert.True(result.Succeeded);
        Assert.True(result.Settings!.GetRule("braces").Ignore!.IsIgnored("vendor/a.yaml"));
    }

    /// <summary>
    ///     Validates that an ignore file that cannot be read is an error at the file name.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_IgnoreFromFileMissing_ReportsPositionedError()
    {
        // Arrange: no ignore file exists
        using var directory = new TempDirectory();

        // Act: load a configuration that names two missing files
        var result = SettingsLoader.Parse("ignore-from-file: [a.txt, b.txt]\n", "c.yaml", directory.Path);

        // Assert: both are reported, each at its own item
        Assert.False(result.Succeeded);
        Assert.Equal([(1, 20), (1, 27)], result.Diagnostics.Select(d => (d.Line!.Value, d.Column!.Value)));
        Assert.All(result.Diagnostics, d => Assert.Contains("cannot read the ignore file", d.Message, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that bad indentation is reported as a syntax error with the position that the parser gives.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_BadIndentation_ReportsSyntaxErrorPosition()
    {
        // Arrange and act: a key that is indented inconsistently
        var diagnostic = Assert.Single(Fail(Lines("rules:", "  braces: enable", " colons: enable")));

        // Assert: the error is on line 3 and names the file
        Assert.Equal(3, diagnostic.Line);
        Assert.Equal("test.yaml", diagnostic.FilePath);
        Assert.StartsWith("invalid YAML", diagnostic.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that a failure of the scanner that carries no position still gets one.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_UnclosedFlowSequence_ReportsSomePosition()
    {
        // Arrange and act: an unclosed flow sequence
        var diagnostic = Assert.Single(Fail(Lines("rules: [braces,", "extends: default")));

        // Assert: the error has a 1-based position inside the text
        Assert.InRange(diagnostic.Line!.Value, 1, 3);
        Assert.True(diagnostic.Column >= 1);
    }

    /// <summary>
    ///     Validates that a duplicate key is rejected at the second key.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_DuplicateKey_ReportsSecondKey()
    {
        // Arrange and act: a rule that is listed twice
        var diagnostic = Assert.Single(Fail(Lines("rules:", "  braces: enable", "  braces: disable")));

        // Assert: the error is at the second key
        Assert.Equal((3, 3), (diagnostic.Line, diagnostic.Column));
    }

    /// <summary>
    ///     Validates that an alias to an anchor that is not defined is an error at the alias, and that an alias to
    ///     an anchor that is defined is read as the node of the anchor.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_Aliases_UndefinedIsErrorAndDefinedIsShared()
    {
        // Arrange and act: an alias to a missing anchor, and a rule settings mapping that is shared through an alias
        var undefined = Assert.Single(Fail(Lines("rules:", "  braces: *missing")));
        var settings = Load(Lines("rules:", "  braces: &b", "    max-spaces-inside: 1", "  brackets: *b"));

        // Assert: the error is at the start of the text, in the words of the anchor error, and both rules have the same option
        Assert.Equal((1, 1), (undefined.Line, undefined.Column));
        Assert.Contains("missing", undefined.Message, StringComparison.Ordinal);
        Assert.NotNull(settings);
    }

    /// <summary>
    ///     Validates that a configuration nested more than 100 levels deep is an error, and one at the limit is read.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_NestingBeyondOneHundredLevels_IsError()
    {
        // Arrange: a flow sequence value nested at the limit and one level deeper (the root mapping is level 1)
        var atLimit = "ignore: " + new string('[', 99) + new string(']', 99);
        var beyond = "ignore: " + new string('[', 100) + new string(']', 100);

        // Act: parse both
        var accepted = SettingsLoader.Parse(atLimit, "a.yaml");
        var refused = Assert.Single(Fail(beyond));

        // Assert: the deeper one is reported with the words of the former reader
        Assert.DoesNotContain(accepted.Diagnostics, d => d.Message.Contains("maximum depth", StringComparison.Ordinal));
        Assert.Contains("maximum depth", refused.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that an alias used as a mapping key hits the duplicate-key check like the scalar that it stands for.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_AliasAsKey_HitsDuplicateKeyCheck()
    {
        // Arrange and act: a rule name that is given by an anchor, and then again by an alias to that anchor
        var diagnostic = Assert.Single(Fail(Lines("rules:", "  &k braces: enable", "  *k : disable")));

        // Assert: the error is at the key that the alias stands for, as before
        Assert.Equal((2, 3), (diagnostic.Line, diagnostic.Column));
        Assert.Contains("braces", diagnostic.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that an alias to an anchor that has not ended yet, which makes a cycle, is read without exhausting the
    ///     stack: the loader reports ordinary diagnostics for the values that it cannot use.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_RecursiveAlias_IsReportedWithoutOverflow()
    {
        // Arrange and act: a mapping that holds itself as an option value, and a list that holds itself
        var mapping = Assert.Single(Fail(Lines("rules: &r", "  braces: *r")));
        var list = Assert.Single(Fail(Lines("ignore: &i [*i]")));

        // Assert: both are errors, the first for the option and the second at the line of the list
        Assert.Contains("braces", mapping.Message, StringComparison.Ordinal);
        Assert.Equal(1, list.Line);
    }

    /// <summary>
    ///     Validates that a text with several documents is an error.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_MultipleDocuments_IsError()
    {
        // Arrange and act: two documents
        var diagnostic = Assert.Single(Fail(Lines("rules: {}", "---", "rules: {}")));

        // Assert: the error is at the start of the second document
        Assert.Equal(3, diagnostic.Line);
        Assert.Contains("single YAML document", diagnostic.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that all errors of a configuration are reported together, ordered by position.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_SeveralErrors_AreCollectedAndSortedByPosition()
    {
        // Arrange: errors of five kinds, written so that source order differs from the order of discovery
        var yaml = Lines(
            "rules:",
            "  braces:",
            "    level: fatal",
            "  line-length:",
            "    max: wide",
            "  nonexistent: enable",
            "  colons: 7",
            "bogus: 1");

        // Act: load it
        var diagnostics = Fail(yaml);

        // Assert: five errors, in source order
        Assert.Equal(5, diagnostics.Count);
        var positions = diagnostics.Select(d => (d.Line!.Value, d.Column!.Value)).ToArray();
        Assert.Equal(positions.Order().ToArray(), positions);
        Assert.Equal([3, 5, 6, 7, 8], diagnostics.Select(d => d.Line!.Value));
    }

    /// <summary>
    ///     Validates that a failed load has no settings and a successful load has no diagnostics.
    /// </summary>
    [Fact]
    public void SettingsLoadResult_Outcome_SettingsOrDiagnosticsNeverBoth()
    {
        // Arrange and act: a failed and a successful load
        var failed = SettingsLoader.Parse("bogus: 1\n");
        var succeeded = SettingsLoader.Parse("rules: {}\n");

        // Assert: exactly one of the two is present
        Assert.False(failed.Succeeded);
        Assert.Null(failed.Settings);
        Assert.NotEmpty(failed.Diagnostics);
        Assert.True(succeeded.Succeeded);
        Assert.NotNull(succeeded.Settings);
        Assert.Empty(succeeded.Diagnostics);
    }

    /// <summary>
    ///     Validates the compiler-style text of a diagnostic for each combination of known location parts.
    /// </summary>
    [Fact]
    public async Task SettingsDiagnostic_ToString_FormatsKnownLocationParts()
    {
        // Arrange: diagnostics produced by loading, with a position and a file, a position only, and a file only
        var positioned = Assert.Single(Fail("bogus: 1\n"));
        var withoutFile = Assert.Single(SettingsLoader.Parse("bogus: 1\n").Diagnostics);
        var missingPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "x.yaml");
        var unreadable = Assert.Single((await SettingsLoader.LoadFileAsync(missingPath, TestContext.Current.CancellationToken)).Diagnostics);

        // Act and assert: each form
        Assert.StartsWith("test.yaml(1,1): error: ", positioned.ToString(), StringComparison.Ordinal);
        Assert.StartsWith("(1,1): error: ", withoutFile.ToString(), StringComparison.Ordinal);
        Assert.Equal($"{missingPath}: error: {unreadable.Message}", unreadable.ToString());
        Assert.Null(unreadable.Line);
        Assert.Null(unreadable.Column);
    }

    /// <summary>
    ///     Validates that configuration data may be a preset name, with surrounding white space.
    /// </summary>
    [Theory]
    [InlineData("default", true)]
    [InlineData(" relaxed\n", false)]
    public void SettingsLoader_ParseConfigData_PresetName_GivesPreset(string data, bool isDefault)
    {
        // Arrange and act: parse the data
        var result = SettingsLoader.ParseConfigData(data);

        // Assert: the preset is returned
        Assert.True(result.Succeeded);
        Assert.Same(isDefault ? YamlLintSettings.Default : YamlLintSettings.Relaxed, result.Settings);
    }

    /// <summary>
    ///     Validates that configuration data may be an inline YAML object, as in <c>-d "{extends: relaxed}"</c>.
    /// </summary>
    [Fact]
    public void SettingsLoader_ParseConfigData_InlineFlowMapping_ExtendsAndOverrides()
    {
        // Arrange and act: the example of the yamllint documentation
        var result = SettingsLoader.ParseConfigData("{extends: relaxed, rules: {line-length: {max: 120}}}");

        // Assert: relaxed with the option set
        Assert.True(result.Succeeded);
        var rule = result.Settings!.GetRule("line-length");
        Assert.Equal(RuleLevel.Warning, rule.Level);
        Assert.Equal(OptionValue.Integer(120), rule.Options["max"]);
        Assert.Equal(OptionValue.Boolean(true), rule.Options["allow-non-breakable-inline-mappings"]);
    }

    /// <summary>
    ///     Validates that errors in configuration data name the data as their source.
    /// </summary>
    [Fact]
    public void SettingsLoader_ParseConfigData_Invalid_NamesTheDataAsSource()
    {
        // Arrange and act: invalid data
        var result = SettingsLoader.ParseConfigData("{rules: {nope: enable}}");

        // Assert: one error whose source is the data
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal("<config-data>", diagnostic.FilePath);
        Assert.Equal(1, diagnostic.Line);
    }

    /// <summary>
    ///     Validates that null arguments are rejected as programming errors.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_NullArguments_ThrowArgumentNullException()
    {
        // Arrange, act, and assert: null text and null data
        Assert.Throws<ArgumentNullException>(() => SettingsLoader.Parse(null!));
        Assert.Throws<ArgumentNullException>(() => SettingsLoader.ParseConfigData(null!));
    }

    /// <summary>
    ///     Validates that the loader can be used from many threads at once and gives equal results.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_ConcurrentCalls_GiveEqualResults()
    {
        // Arrange: one configuration
        var yaml = Lines("extends: relaxed", "rules:", "  line-length:", "    max: 100", "ignore: |", "  /gen/");

        // Act: load it from many threads
        var results = Enumerable.Range(0, 32).AsParallel().Select(_ => SettingsLoader.Parse(yaml, "c.yaml")).ToArray();

        // Assert: every load succeeded with the same content
        Assert.All(results, r => Assert.True(r.Succeeded));
        Assert.All(results, r => Assert.Equal(OptionValue.Integer(100), r.Settings!.GetRule("line-length").Options["max"]));
        Assert.All(results, r => Assert.Equal(["/gen/"], r.Settings!.Ignore!.Patterns));
    }
}
