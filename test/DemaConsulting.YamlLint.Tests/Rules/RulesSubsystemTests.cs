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

using DemaConsulting.YamlLint.Fixing;
using DemaConsulting.YamlLint.Rules;
using DemaConsulting.YamlLint.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tests.Rules;

/// <summary>
///     Subsystem tests for the Rules subsystem: the catalog, the option handling, and the source view
///     working together.
/// </summary>
/// <remarks>
///     The tests of the individual rules are unit tests; these tests prove that the units of the subsystem
///     fit together through the catalog, using a small rule that is defined here so that the tests do not
///     depend on which rules happen to be implemented.
/// </remarks>
public class RulesSubsystemTests
{
    /// <summary>
    ///     A rule that reports every line longer than a limit given by the option <c>max</c>.
    /// </summary>
    private sealed class LongLineRule : ILintRule
    {
        /// <summary>
        ///     The longest accepted line, in characters.
        /// </summary>
        private readonly int _max;

        /// <summary>
        ///     Initializes a new instance of the <see cref="LongLineRule"/> class.
        /// </summary>
        /// <param name="max">The longest accepted line, in characters.</param>
        private LongLineRule(int max) => _max = max;

        /// <summary>
        ///     Gets the descriptor that registers this rule with the catalog under the name <c>line-length</c>.
        /// </summary>
        public static RuleDescriptor Descriptor { get; } = new("line-length", options =>
        {
            var reader = new OptionReader(options, "max");
            var max = reader.ReadInteger("max", 10);
            return RuleCreation.FromReader(reader, () => new LongLineRule(max));
        });

        /// <inheritdoc/>
        public string Id => "line-length";

        /// <inheritdoc/>
        public IEnumerable<RuleFinding> Check(SourceDocument document) =>
            document.Lines
                .Where(line => line.Length > _max)
                .Select(line => new RuleFinding(line.Number, _max + 1, $"line too long ({line.Length} > {_max} characters)"));
    }

    /// <summary>
    ///     Validates that the catalog knows exactly the 23 rule names that yamllint defines, and rejects a name
    ///     that yamllint does not define.
    /// </summary>
    [Fact]
    public void RulesSubsystem_Catalog_KnownNames_AreExactlyTheYamllintRules()
    {
        // Arrange: the rule names of yamllint 1.38, written out here so that an omitted or extra name is detected
        string[] yamllintRules =
        [
            "anchors", "braces", "brackets", "colons", "commas", "comments", "comments-indentation", "document-end",
            "document-start", "empty-lines", "empty-values", "float-values", "hyphens", "indentation",
            "key-duplicates", "key-ordering", "line-length", "new-line-at-end-of-file", "new-lines", "octal-values",
            "quoted-strings", "trailing-spaces", "truthy"
        ];
        var options = new Dictionary<string, OptionValue>();

        // Act: ask the catalog about each yamllint name and about names that yamllint does not define
        var known = yamllintRules.Select(RuleCatalog.IsKnown).ToList();
        var unknown = new[] { "no-such-rule", "Colons", string.Empty, "colons " }.Select(RuleCatalog.IsKnown).ToList();

        // Assert: the catalog lists exactly the yamllint names, accepts each, rejects the others, and refuses to
        // create a rule for a name that yamllint does not define
        Assert.Equal(23, yamllintRules.Length);
        Assert.Equal(yamllintRules, RuleCatalog.RuleIds);
        Assert.All(known, k => Assert.True(k));
        Assert.All(unknown, k => Assert.False(k));
        Assert.Throws<ArgumentException>(() => RuleCatalog.Create("no-such-rule", options));
        Assert.All(RuleCatalog.ImplementedRuleIds, id => Assert.Contains(id, yamllintRules));
    }

    /// <summary>
    ///     Validates that every yamllint rule name can be created from the catalog without options, whether
    ///     or not this version implements it.
    /// </summary>
    [Fact]
    public void RulesSubsystem_CatalogToRules_AllRuleIdsKnown_CreateWithoutProblems()
    {
        // Arrange: no options
        var options = new Dictionary<string, OptionValue>();

        // Act: create every known rule from the catalog
        var creations = RuleCatalog.RuleIds.Select(id => (Id: id, Creation: RuleCatalog.Create(id, options))).ToList();

        // Assert: no rule reports a problem, implemented rules are created with their own id, and the
        // others are accepted without a rule
        Assert.All(creations, c => Assert.Empty(c.Creation.Problems));
        Assert.All(
            creations,
            c =>
            {
                if (RuleCatalog.IsImplemented(c.Id))
                {
                    Assert.Equal(c.Id, c.Creation.Rule?.Id);
                }
                else
                {
                    Assert.Null(c.Creation.Rule);
                }
            });
    }

    /// <summary>
    ///     Validates that a rule created through the catalog from validated options checks a document made by
    ///     the source view and reports findings with the line and column of the violation.
    /// </summary>
    [Fact]
    public void RulesSubsystem_CatalogToRules_OptionsAndDocument_ProduceFindings()
    {
        // Arrange: a catalog with one rule, an option that tightens the limit, and a two-line document
        RuleDescriptor[] descriptors = [LongLineRule.Descriptor];
        var options = new Dictionary<string, OptionValue> { ["max"] = OptionValue.Integer(5) };
        var document = SourceDocument.Create(Yaml.Lines("short", "this is long"));

        // Act: create the rule through the catalog and check the document
        var creation = RuleCatalog.Create(descriptors, "line-length", options);
        var findings = creation.Rule!.Check(document).ToList();

        // Assert: only the long second line is reported, at the column after the limit
        var finding = Assert.Single(findings);
        Assert.Equal(new RuleFinding(2, 6, "line too long (12 > 5 characters)"), finding);
    }

    /// <summary>
    ///     Validates that invalid options are reported through the catalog before any document is checked.
    /// </summary>
    [Fact]
    public void RulesSubsystem_CatalogToRules_InvalidOptions_ReportedBeforeChecking()
    {
        // Arrange: a catalog with one rule and options with a wrong kind and an unknown name
        RuleDescriptor[] descriptors = [LongLineRule.Descriptor];
        var options = new Dictionary<string, OptionValue>
        {
            ["max"] = OptionValue.Boolean(true),
            ["width"] = OptionValue.Integer(3)
        };

        // Act: create the rule through the catalog
        var creation = RuleCatalog.Create(descriptors, "line-length", options);

        // Assert: no rule, and the problems name the options
        Assert.Null(creation.Rule);
        Assert.Equal(["width", "max"], creation.Problems.Select(p => p.OptionName));
    }

    /// <summary>
    ///     Validates that two rules created from the same catalog do not influence each other.
    /// </summary>
    [Fact]
    public void RulesSubsystem_CatalogToRules_TwoRulesFromOneCatalog_AreIndependent()
    {
        // Arrange: one rule type created twice with different limits, and one document
        RuleDescriptor[] descriptors = [LongLineRule.Descriptor];
        var narrow = RuleCatalog.Create(
            descriptors,
            "line-length",
            new Dictionary<string, OptionValue> { ["max"] = OptionValue.Integer(3) }).Rule!;
        var wide = RuleCatalog.Create(
            descriptors,
            "line-length",
            new Dictionary<string, OptionValue> { ["max"] = OptionValue.Integer(30) }).Rule!;
        var document = SourceDocument.Create(Yaml.Lines("abcd", "word"));

        // Act: check the same document with both rules, narrow first
        var narrowFindings = narrow.Check(document).ToList();
        var wideFindings = wide.Check(document).ToList();

        // Assert: each rule applied its own limit
        Assert.Equal(2, narrowFindings.Count);
        Assert.Empty(wideFindings);
    }

    /// <summary>
    ///     Creates every implemented rule from the real catalog without options and checks a text with each.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <returns>The findings of each implemented rule, by rule identifier.</returns>
    private static Dictionary<string, List<RuleFinding>> CheckWithImplementedRules(string text)
    {
        var document = SourceDocument.Create(text);
        var noOptions = new Dictionary<string, OptionValue>();
        return RuleCatalog.ImplementedRuleIds.ToDictionary(
            id => id,
            id => RuleCatalog.Create(id, noOptions).Rule!.Check(document).ToList());
    }

    /// <summary>
    ///     Validates that every implemented rule can be created through the catalog and rejects an option that
    ///     it does not have, naming the option.
    /// </summary>
    [Fact]
    public void RulesSubsystem_ImplementedRules_CreateFromCatalog_AcceptDefaultsAndRejectUnknownOption()
    {
        // Arrange: no options, and an option that no rule has
        var none = new Dictionary<string, OptionValue>();
        var unknown = new Dictionary<string, OptionValue> { ["no-such-option"] = OptionValue.Boolean(true) };

        // Act: create each implemented rule both ways
        var created = RuleCatalog.ImplementedRuleIds.Select(id => (Id: id, Creation: RuleCatalog.Create(id, none))).ToList();
        var rejected = RuleCatalog.ImplementedRuleIds.Select(id => RuleCatalog.Create(id, unknown)).ToList();

        // Assert: each rule is created with its identifier; each rejection names the unknown option
        Assert.NotEmpty(created);
        Assert.All(created, c => Assert.Equal(c.Id, c.Creation.Rule?.Id));
        Assert.All(created, c => Assert.Empty(c.Creation.Problems));
        Assert.All(rejected, r => Assert.Null(r.Rule));
        Assert.All(rejected, r => Assert.Contains(r.Problems, p => p.OptionName == "no-such-option"));
    }

    /// <summary>
    ///     Validates that the lists of the catalog that the Rules subsystem exposes cannot be changed by callers.
    /// </summary>
    [Fact]
    public void RulesSubsystem_Catalog_Lists_CannotBeChangedByCallers()
    {
        // Arrange: the lists of known and implemented rules
        var known = Assert.IsType<IList<string>>(RuleCatalog.RuleIds, exactMatch: false);
        var implemented = Assert.IsType<IList<string>>(RuleCatalog.ImplementedRuleIds, exactMatch: false);

        // Act and assert: both are read-only, and a rule is created from an implemented name as before
        Assert.True(known.IsReadOnly);
        Assert.True(implemented.IsReadOnly);
        Assert.Throws<NotSupportedException>(() => known.Add("extra"));
        Assert.NotNull(RuleCatalog.Create(implemented[0], new Dictionary<string, OptionValue>()).Rule);
    }

    /// <summary>
    ///     Validates that every option of every implemented rule accepts values of its documented kind and
    ///     range through the catalog, including the limits that switch a check off with -1.
    /// </summary>
    /// <param name="ruleId">The rule name.</param>
    /// <param name="option">The option name.</param>
    /// <param name="spec">The valid value as <c>kind:value</c>, where the kind is <c>boolean</c>, <c>integer</c>, <c>text</c>, or <c>list</c> (the items separated by commas).</param>
    [Theory]
    [InlineData("line-length", "max", "integer:120")]
    [InlineData("line-length", "allow-non-breakable-words", "boolean:false")]
    [InlineData("line-length", "allow-non-breakable-inline-mappings", "boolean:true")]
    [InlineData("empty-lines", "max", "integer:5")]
    [InlineData("empty-lines", "max-start", "integer:3")]
    [InlineData("empty-lines", "max-end", "integer:1")]
    [InlineData("new-lines", "type", "text:unix")]
    [InlineData("new-lines", "type", "text:dos")]
    [InlineData("new-lines", "type", "text:platform")]
    [InlineData("document-start", "present", "boolean:true")]
    [InlineData("document-start", "present", "boolean:false")]
    [InlineData("document-end", "present", "boolean:true")]
    [InlineData("document-end", "present", "boolean:false")]
    [InlineData("colons", "max-spaces-before", "integer:-1")]
    [InlineData("colons", "max-spaces-before", "integer:3")]
    [InlineData("colons", "max-spaces-after", "integer:-1")]
    [InlineData("colons", "max-spaces-after", "integer:3")]
    [InlineData("commas", "max-spaces-before", "integer:-1")]
    [InlineData("commas", "max-spaces-before", "integer:2")]
    [InlineData("commas", "min-spaces-after", "integer:-1")]
    [InlineData("commas", "min-spaces-after", "integer:2")]
    [InlineData("commas", "max-spaces-after", "integer:-1")]
    [InlineData("commas", "max-spaces-after", "integer:2")]
    [InlineData("hyphens", "max-spaces-after", "integer:-1")]
    [InlineData("hyphens", "max-spaces-after", "integer:4")]
    [InlineData("indentation", "spaces", "integer:1")]
    [InlineData("indentation", "spaces", "integer:4")]
    [InlineData("indentation", "spaces", "text:consistent")]
    [InlineData("indentation", "indent-sequences", "boolean:true")]
    [InlineData("indentation", "indent-sequences", "boolean:false")]
    [InlineData("indentation", "indent-sequences", "text:whatever")]
    [InlineData("indentation", "indent-sequences", "text:consistent")]
    [InlineData("indentation", "check-multi-line-strings", "boolean:true")]
    [InlineData("indentation", "check-multi-line-strings", "boolean:false")]
    [InlineData("braces", "forbid", "boolean:true")]
    [InlineData("braces", "forbid", "boolean:false")]
    [InlineData("braces", "forbid", "text:non-empty")]
    [InlineData("braces", "min-spaces-inside", "integer:-1")]
    [InlineData("braces", "min-spaces-inside", "integer:2")]
    [InlineData("braces", "max-spaces-inside", "integer:-1")]
    [InlineData("braces", "max-spaces-inside", "integer:2")]
    [InlineData("braces", "min-spaces-inside-empty", "integer:-1")]
    [InlineData("braces", "min-spaces-inside-empty", "integer:1")]
    [InlineData("braces", "max-spaces-inside-empty", "integer:-1")]
    [InlineData("braces", "max-spaces-inside-empty", "integer:1")]
    [InlineData("brackets", "forbid", "boolean:true")]
    [InlineData("brackets", "forbid", "boolean:false")]
    [InlineData("brackets", "forbid", "text:non-empty")]
    [InlineData("brackets", "min-spaces-inside", "integer:-1")]
    [InlineData("brackets", "min-spaces-inside", "integer:2")]
    [InlineData("brackets", "max-spaces-inside", "integer:-1")]
    [InlineData("brackets", "max-spaces-inside", "integer:2")]
    [InlineData("brackets", "min-spaces-inside-empty", "integer:-1")]
    [InlineData("brackets", "min-spaces-inside-empty", "integer:1")]
    [InlineData("brackets", "max-spaces-inside-empty", "integer:-1")]
    [InlineData("brackets", "max-spaces-inside-empty", "integer:1")]
    [InlineData("comments", "require-starting-space", "boolean:false")]
    [InlineData("comments", "require-starting-space", "boolean:true")]
    [InlineData("comments", "ignore-shebangs", "boolean:false")]
    [InlineData("comments", "ignore-shebangs", "boolean:true")]
    [InlineData("comments", "min-spaces-from-content", "integer:-1")]
    [InlineData("comments", "min-spaces-from-content", "integer:4")]
    [InlineData("truthy", "allowed-values", "list:true,false")]
    [InlineData("truthy", "allowed-values", "list:yes,no,on,off")]
    [InlineData("truthy", "allowed-values", "list:")]
    [InlineData("truthy", "check-keys", "boolean:true")]
    [InlineData("truthy", "check-keys", "boolean:false")]
    [InlineData("octal-values", "forbid-implicit-octal", "boolean:true")]
    [InlineData("octal-values", "forbid-implicit-octal", "boolean:false")]
    [InlineData("octal-values", "forbid-explicit-octal", "boolean:true")]
    [InlineData("octal-values", "forbid-explicit-octal", "boolean:false")]
    [InlineData("float-values", "require-numeral-before-decimal", "boolean:true")]
    [InlineData("float-values", "require-numeral-before-decimal", "boolean:false")]
    [InlineData("float-values", "forbid-scientific-notation", "boolean:true")]
    [InlineData("float-values", "forbid-scientific-notation", "boolean:false")]
    [InlineData("float-values", "forbid-nan", "boolean:true")]
    [InlineData("float-values", "forbid-nan", "boolean:false")]
    [InlineData("float-values", "forbid-inf", "boolean:true")]
    [InlineData("float-values", "forbid-inf", "boolean:false")]
    [InlineData("empty-values", "forbid-in-block-mappings", "boolean:true")]
    [InlineData("empty-values", "forbid-in-block-mappings", "boolean:false")]
    [InlineData("empty-values", "forbid-in-flow-mappings", "boolean:true")]
    [InlineData("empty-values", "forbid-in-flow-mappings", "boolean:false")]
    [InlineData("empty-values", "forbid-in-block-sequences", "boolean:true")]
    [InlineData("empty-values", "forbid-in-block-sequences", "boolean:false")]
    [InlineData("anchors", "forbid-undeclared-aliases", "boolean:false")]
    [InlineData("anchors", "forbid-duplicated-anchors", "boolean:true")]
    [InlineData("anchors", "forbid-unused-anchors", "boolean:true")]
    [InlineData("key-duplicates", "forbid-duplicated-merge-keys", "boolean:true")]
    [InlineData("key-ordering", "ignored-keys", "list:^name$,x")]
    [InlineData("quoted-strings", "quote-type", "text:single")]
    [InlineData("quoted-strings", "quote-type", "text:consistent")]
    [InlineData("quoted-strings", "required", "text:only-when-needed")]
    [InlineData("quoted-strings", "required", "boolean:false")]
    [InlineData("quoted-strings", "allow-quoted-quotes", "boolean:true")]
    [InlineData("quoted-strings", "check-keys", "boolean:true")]
    public void RulesSubsystem_ImplementedRules_ValidOptionValue_IsAcceptedThroughCatalog(string ruleId, string option, string spec)
    {
        // Arrange: one option with a value of the documented kind and range
        var parts = spec.Split(':', 2);
        OptionValue value = parts[0] switch
        {
            "boolean" => OptionValue.Boolean(bool.Parse(parts[1])),
            "integer" => OptionValue.Integer(int.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture)),
            "list" => OptionValue.List(parts[1].Length == 0 ? [] : parts[1].Split(',')),
            _ => OptionValue.Text(parts[1])
        };
        var options = new Dictionary<string, OptionValue> { [option] = value };

        // Act: create the rule through the catalog
        var creation = RuleCatalog.Create(ruleId, options);

        // Assert: the rule is created with its identifier and no option is reported
        Assert.Empty(creation.Problems);
        Assert.Equal(ruleId, creation.Rule?.Id);
    }

    /// <summary>
    ///     Validates that an option of an implemented rule with a value of the wrong kind or out of range is
    ///     reported through the catalog, naming the option.
    /// </summary>
    /// <param name="ruleId">The rule name.</param>
    /// <param name="option">The option name.</param>
    /// <param name="kind">The kind of the invalid value: <c>text</c>, <c>integer</c>, <c>negative</c> (-1), <c>below</c> (-2), <c>boolean</c>, or <c>list</c>.</param>
    [Theory]
    [InlineData("line-length", "max", "text")]
    [InlineData("line-length", "max", "negative")]
    [InlineData("line-length", "max", "boolean")]
    [InlineData("line-length", "allow-non-breakable-words", "integer")]
    [InlineData("line-length", "allow-non-breakable-words", "text")]
    [InlineData("line-length", "allow-non-breakable-inline-mappings", "integer")]
    [InlineData("line-length", "allow-non-breakable-inline-mappings", "list")]
    [InlineData("empty-lines", "max", "negative")]
    [InlineData("empty-lines", "max", "text")]
    [InlineData("empty-lines", "max-start", "negative")]
    [InlineData("empty-lines", "max-start", "boolean")]
    [InlineData("empty-lines", "max-end", "negative")]
    [InlineData("empty-lines", "max-end", "list")]
    [InlineData("new-lines", "type", "integer")]
    [InlineData("new-lines", "type", "text")]
    [InlineData("new-lines", "type", "list")]
    [InlineData("document-start", "present", "integer")]
    [InlineData("document-start", "present", "text")]
    [InlineData("document-start", "present", "list")]
    [InlineData("document-end", "present", "integer")]
    [InlineData("document-end", "present", "text")]
    [InlineData("document-end", "present", "list")]
    [InlineData("colons", "max-spaces-before", "text")]
    [InlineData("colons", "max-spaces-before", "below")]
    [InlineData("colons", "max-spaces-after", "boolean")]
    [InlineData("colons", "max-spaces-after", "below")]
    [InlineData("commas", "max-spaces-before", "list")]
    [InlineData("commas", "max-spaces-before", "below")]
    [InlineData("commas", "min-spaces-after", "text")]
    [InlineData("commas", "min-spaces-after", "below")]
    [InlineData("commas", "max-spaces-after", "boolean")]
    [InlineData("commas", "max-spaces-after", "below")]
    [InlineData("hyphens", "max-spaces-after", "text")]
    [InlineData("hyphens", "max-spaces-after", "below")]
    [InlineData("indentation", "spaces", "boolean")]
    [InlineData("indentation", "spaces", "text")]
    [InlineData("indentation", "spaces", "negative")]
    [InlineData("indentation", "spaces", "list")]
    [InlineData("indentation", "indent-sequences", "integer")]
    [InlineData("indentation", "indent-sequences", "text")]
    [InlineData("indentation", "indent-sequences", "list")]
    [InlineData("indentation", "check-multi-line-strings", "integer")]
    [InlineData("indentation", "check-multi-line-strings", "text")]
    [InlineData("braces", "forbid", "integer")]
    [InlineData("braces", "forbid", "text")]
    [InlineData("braces", "forbid", "list")]
    [InlineData("braces", "min-spaces-inside", "boolean")]
    [InlineData("braces", "max-spaces-inside", "below")]
    [InlineData("braces", "min-spaces-inside-empty", "text")]
    [InlineData("braces", "max-spaces-inside-empty", "below")]
    [InlineData("brackets", "forbid", "integer")]
    [InlineData("brackets", "forbid", "text")]
    [InlineData("brackets", "forbid", "list")]
    [InlineData("brackets", "min-spaces-inside", "boolean")]
    [InlineData("brackets", "max-spaces-inside", "below")]
    [InlineData("brackets", "min-spaces-inside-empty", "text")]
    [InlineData("brackets", "max-spaces-inside-empty", "below")]
    [InlineData("comments", "require-starting-space", "integer")]
    [InlineData("comments", "require-starting-space", "text")]
    [InlineData("comments", "ignore-shebangs", "integer")]
    [InlineData("comments", "ignore-shebangs", "list")]
    [InlineData("comments", "min-spaces-from-content", "boolean")]
    [InlineData("comments", "min-spaces-from-content", "below")]
    [InlineData("truthy", "allowed-values", "boolean")]
    [InlineData("truthy", "allowed-values", "integer")]
    [InlineData("truthy", "allowed-values", "text")]
    [InlineData("truthy", "allowed-values", "list")]
    [InlineData("truthy", "check-keys", "integer")]
    [InlineData("truthy", "check-keys", "text")]
    [InlineData("truthy", "check-keys", "list")]
    [InlineData("octal-values", "forbid-implicit-octal", "integer")]
    [InlineData("octal-values", "forbid-implicit-octal", "text")]
    [InlineData("octal-values", "forbid-explicit-octal", "integer")]
    [InlineData("octal-values", "forbid-explicit-octal", "list")]
    [InlineData("float-values", "require-numeral-before-decimal", "integer")]
    [InlineData("float-values", "forbid-scientific-notation", "text")]
    [InlineData("float-values", "forbid-nan", "list")]
    [InlineData("float-values", "forbid-inf", "integer")]
    [InlineData("empty-values", "forbid-in-block-mappings", "integer")]
    [InlineData("empty-values", "forbid-in-flow-mappings", "text")]
    [InlineData("empty-values", "forbid-in-block-sequences", "list")]
    [InlineData("anchors", "forbid-undeclared-aliases", "text")]
    [InlineData("anchors", "forbid-duplicated-anchors", "integer")]
    [InlineData("anchors", "forbid-unused-anchors", "list")]
    [InlineData("key-duplicates", "forbid-duplicated-merge-keys", "integer")]
    [InlineData("key-duplicates", "forbid-duplicated-merge-keys", "text")]
    [InlineData("key-ordering", "ignored-keys", "text")]
    [InlineData("key-ordering", "ignored-keys", "boolean")]
    [InlineData("quoted-strings", "quote-type", "integer")]
    [InlineData("quoted-strings", "quote-type", "text")]
    [InlineData("quoted-strings", "required", "text")]
    [InlineData("quoted-strings", "required", "integer")]
    [InlineData("quoted-strings", "allow-quoted-quotes", "list")]
    [InlineData("quoted-strings", "check-keys", "integer")]
    [InlineData("quoted-strings", "extra-required", "text")]
    [InlineData("quoted-strings", "extra-allowed", "boolean")]
    public void RulesSubsystem_ImplementedRules_InvalidOptionValue_IsReportedWithOptionName(string ruleId, string option, string kind)
    {
        // Arrange: one option with a value that the rule cannot accept
        OptionValue value = kind switch
        {
            "text" => OptionValue.Text("mac"),
            "integer" => OptionValue.Integer(7),
            "negative" => OptionValue.Integer(-1),
            "below" => OptionValue.Integer(-2),
            "boolean" => OptionValue.Boolean(true),
            _ => OptionValue.List(["a"])
        };
        var options = new Dictionary<string, OptionValue> { [option] = value };

        // Act: create the rule through the catalog
        var creation = RuleCatalog.Create(ruleId, options);

        // Assert: no rule, and the single problem names the option
        Assert.Null(creation.Rule);
        Assert.Equal(option, Assert.Single(creation.Problems).OptionName);
    }

    /// <summary>
    ///     Validates that the implemented rules that have no options reject any option.
    /// </summary>
    /// <param name="ruleId">The rule name.</param>
    [Theory]
    [InlineData("trailing-spaces")]
    [InlineData("new-line-at-end-of-file")]
    [InlineData("comments-indentation")]
    public void RulesSubsystem_ImplementedRulesWithoutOptions_AnyOption_IsReported(string ruleId)
    {
        // Arrange: an option that the rule does not have
        var options = new Dictionary<string, OptionValue> { ["max"] = OptionValue.Integer(1) };

        // Act: create the rule through the catalog
        var creation = RuleCatalog.Create(ruleId, options);

        // Assert: no rule, and the option is reported
        Assert.Null(creation.Rule);
        Assert.Equal("max", Assert.Single(creation.Problems).OptionName);
    }

    /// <summary>
    ///     Validates that the implemented rules report the expected findings on one document that violates
    ///     several of them.
    /// </summary>
    [Fact]
    public void RulesSubsystem_ImplementedRules_OneDocument_EachRuleReportsItsFindings()
    {
        // Arrange: a first line with a trailing space and a carriage return and line feed, three blank lines, and
        // a last line that is one character too long and has no terminator
        var text = "a: 1 \r\n" + "\n\n\n" + "b: " + new string('x', 78);

        // Act: check with every implemented rule created from the catalog
        var findings = CheckWithImplementedRules(text);

        // Assert: each rule reports its own finding at its own position
        Assert.Equal([new RuleFinding(1, 5, "trailing spaces")], findings["trailing-spaces"]);
        Assert.Equal([new RuleFinding(1, 6, "wrong new line character: expected \\n")], findings["new-lines"]);
        Assert.Equal([new RuleFinding(5, 82, "no new line character at the end of file")], findings["new-line-at-end-of-file"]);
        Assert.Equal([new RuleFinding(5, 81, "line too long (81 > 80 characters)")], findings["line-length"]);
        Assert.Equal([new RuleFinding(4, 1, "too many blank lines (3 > 2)")], findings["empty-lines"]);
        Assert.Equal([new RuleFinding(1, 1, "missing document start \"---\"")], findings["document-start"]);
        Assert.Equal([new RuleFinding(4, 1, "missing document end \"...\"")], findings["document-end"]);
    }

    /// <summary>
    ///     Validates that the document marker rules report the missing markers of a stream with two documents, each
    ///     with its own message and position.
    /// </summary>
    [Fact]
    public void RulesSubsystem_DocumentMarkerRules_TwoDocuments_EachRuleReportsItsFindings()
    {
        // Arrange: a first document without a start marker and without an end marker before the next document, and a
        // second document with both markers
        var text = Yaml.Lines("a: 1", "---", "b: 2", "...");

        // Act: check with every implemented rule created from the catalog
        var findings = CheckWithImplementedRules(text);

        // Assert: the start rule reports the first document, and the end rule reports the start of the second
        Assert.Equal([new RuleFinding(1, 1, "missing document start \"---\"")], findings["document-start"]);
        Assert.Equal([new RuleFinding(2, 1, "missing document end \"...\"")], findings["document-end"]);
    }

    /// <summary>
    ///     Validates that the document marker rules, created through the catalog with the option <c>present</c> set
    ///     to <c>false</c>, report the markers that they find.
    /// </summary>
    [Fact]
    public void RulesSubsystem_DocumentMarkerRules_PresentFalse_ReportsForbiddenMarkers()
    {
        // Arrange: a document with both markers, and the two rules created with the markers forbidden
        var document = SourceDocument.Create(Yaml.Lines("---", "a: 1", "..."));
        var options = new Dictionary<string, OptionValue> { ["present"] = OptionValue.Boolean(false) };
        var start = RuleCatalog.Create("document-start", options).Rule!;
        var end = RuleCatalog.Create("document-end", options).Rule!;

        // Act: check the document with both rules
        var startFindings = start.Check(document).ToList();
        var endFindings = end.Check(document).ToList();

        // Assert: each rule reports its own marker at its own position
        Assert.Equal([new RuleFinding(1, 1, "found forbidden document start \"---\"")], startFindings);
        Assert.Equal([new RuleFinding(3, 1, "found forbidden document end \"...\"")], endFindings);
    }

    /// <summary>
    ///     Validates that the implemented rules are independent of each other: a document that violates one
    ///     rule is clean for all the others.
    /// </summary>
    [Fact]
    public void RulesSubsystem_ImplementedRules_SingleViolation_OnlyThatRuleReports()
    {
        // Arrange: one document for each rule that reports with its default options, with exactly one kind of
        // violation; every document that is not about the document markers starts with a marker and ends with an
        // end marker
        var documents = new Dictionary<string, string>
        {
            ["trailing-spaces"] = Yaml.Lines("---", "a: 1 ", "b: 2", "..."),
            ["new-line-at-end-of-file"] = Yaml.LinesWithoutFinalNewline("---", "a: 1", "b: 2", "..."),
            ["new-lines"] = Yaml.LinesCrlf("---", "a: 1", "b: 2", "..."),
            ["line-length"] = Yaml.Lines("---", "a: 1", "b: " + new string('1', 78), "..."),
            ["empty-lines"] = Yaml.Lines("---", "a: 1", string.Empty, string.Empty, string.Empty, "b: 2", "..."),
            ["braces"] = Yaml.Lines("---", "a: { b: 1}", "c: 2", "..."),
            ["brackets"] = Yaml.Lines("---", "a: [ 1]", "c: 2", "..."),
            ["colons"] = Yaml.Lines("---", "a  : 1", "b: 2", "..."),
            ["comments"] = Yaml.Lines("---", "a: 1 # c", "b: 2", "..."),
            ["comments-indentation"] = Yaml.Lines("---", "a: 1", "  # c", "b: 2", "..."),
            ["commas"] = Yaml.Lines("---", "a: [1,2]", "b: 2", "..."),
            ["hyphens"] = Yaml.Lines("---", "a:", "  -   1", "b: 2", "..."),
            ["indentation"] = Yaml.Lines("---", "a:", "  b:", "     c: 1", "..."),
            ["document-start"] = Yaml.Lines("a: 1", "b: 2", "..."),
            ["document-end"] = Yaml.Lines("---", "a: 1", "b: 2"),
            ["truthy"] = Yaml.Lines("---", "a: yes", "b: 2", "..."),
            ["octal-values"] = Yaml.Lines("---", "a: 010", "b: 2", "..."),
            ["empty-values"] = Yaml.Lines("---", "a:", "b: 2", "..."),
            ["anchors"] = Yaml.Lines("---", "a: *x", "b: 2", "..."),
            ["key-duplicates"] = Yaml.Lines("---", "a: 1", "a: 2", "..."),
            ["key-ordering"] = Yaml.Lines("---", "b: 1", "a: 2", "..."),
            ["quoted-strings"] = Yaml.Lines("---", "a: b", "c: 2", "...")
        };

        // Act: check each document with every implemented rule
        var results = documents.ToDictionary(d => d.Key, d => CheckWithImplementedRules(d.Value));

        // Assert: exactly the rule of the document reports
        foreach (var (violated, byRule) in results)
        {
            Assert.All(byRule, r => Assert.Equal(r.Key == violated, r.Value.Count > 0));
        }
    }

    /// <summary>
    ///     Validates that the float-values rule, which reports nothing without an option, is independent of the other
    ///     rules: with an option on, a document that violates only it is clean for all the others.
    /// </summary>
    [Fact]
    public void RulesSubsystem_FloatValuesRule_OptionEnabledSingleViolation_OnlyThatRuleReports()
    {
        // Arrange: a document with one decimal without a digit before the point
        var document = SourceDocument.Create(Yaml.Lines("---", "a: .5", "b: 2", "..."));
        var numeral = new Dictionary<string, OptionValue> { ["require-numeral-before-decimal"] = OptionValue.Boolean(true) };
        var noOptions = new Dictionary<string, OptionValue>();

        // Act: check with float-values and its option, and with every other implemented rule without options
        var results = RuleCatalog.ImplementedRuleIds.ToDictionary(
            id => id,
            id => RuleCatalog.Create(id, id == "float-values" ? numeral : noOptions).Rule!.Check(document).ToList());

        // Assert: only float-values reports
        Assert.All(results, r => Assert.Equal(r.Key == "float-values", r.Value.Count > 0));
    }

    /// <summary>
    ///     Validates that the rules for the values of scalars report the expected findings on one document that
    ///     violates each of them.
    /// </summary>
    [Fact]
    public void RulesSubsystem_ValueRules_OneDocument_EachRuleReportsItsFindings()
    {
        // Arrange: a document with a truthy word, two octal numbers, a decimal without a digit before the point,
        // and an empty value, and the four rules created through the catalog; the float rule needs an option
        var document = SourceDocument.Create(Yaml.Lines("---", "a: yes", "b: 010", "c: .5", "d:", "e: 0o7", "..."));
        var none = new Dictionary<string, OptionValue>();
        var numeral = new Dictionary<string, OptionValue> { ["require-numeral-before-decimal"] = OptionValue.Boolean(true) };

        // Act: check with each rule
        var truthy = RuleCatalog.Create("truthy", none).Rule!.Check(document).ToList();
        var octal = RuleCatalog.Create("octal-values", none).Rule!.Check(document).ToList();
        var floats = RuleCatalog.Create("float-values", numeral).Rule!.Check(document).ToList();
        var empty = RuleCatalog.Create("empty-values", none).Rule!.Check(document).ToList();

        // Assert: each rule reports its own findings at their positions
        Assert.Equal([new RuleFinding(2, 4, "truthy value should be one of [false, true]")], truthy);
        Assert.Equal(
            [
                new RuleFinding(3, 7, "forbidden implicit octal value \"010\""),
                new RuleFinding(6, 7, "forbidden explicit octal value \"0o7\"")
            ],
            octal);
        Assert.Equal([new RuleFinding(4, 4, "forbidden decimal missing 0 prefix \".5\"")], floats);
        Assert.Equal([new RuleFinding(5, 3, "empty value in block mapping")], empty);
    }

    /// <summary>
    ///     Validates that every option of the rules for the values of scalars, set through the catalog, changes
    ///     what the rule reports.
    /// </summary>
    /// <param name="ruleId">The rule name.</param>
    /// <param name="option">The option name.</param>
    /// <param name="spec">The value as <c>kind:value</c>, where the kind is <c>boolean</c> or <c>list</c>.</param>
    /// <param name="text">The text to check.</param>
    /// <param name="expected">The number of findings with the option set.</param>
    [Theory]
    [InlineData("truthy", "allowed-values", "list:yes,no", "a: yes\nb: true\n", 1)]
    [InlineData("truthy", "allowed-values", "list:true,false", "a: yes\nb: true\n", 1)]
    [InlineData("truthy", "check-keys", "boolean:false", "yes: 1\n", 0)]
    [InlineData("truthy", "check-keys", "boolean:true", "yes: 1\n", 1)]
    [InlineData("octal-values", "forbid-implicit-octal", "boolean:false", "a: 010\n", 0)]
    [InlineData("octal-values", "forbid-implicit-octal", "boolean:true", "a: 010\n", 1)]
    [InlineData("octal-values", "forbid-explicit-octal", "boolean:false", "a: 0o10\n", 0)]
    [InlineData("octal-values", "forbid-explicit-octal", "boolean:true", "a: 0o10\n", 1)]
    [InlineData("float-values", "require-numeral-before-decimal", "boolean:true", "a: .5\n", 1)]
    [InlineData("float-values", "require-numeral-before-decimal", "boolean:false", "a: .5\n", 0)]
    [InlineData("float-values", "forbid-scientific-notation", "boolean:true", "a: 1e3\n", 1)]
    [InlineData("float-values", "forbid-scientific-notation", "boolean:false", "a: 1e3\n", 0)]
    [InlineData("float-values", "forbid-nan", "boolean:true", "a: .nan\n", 1)]
    [InlineData("float-values", "forbid-nan", "boolean:false", "a: .nan\n", 0)]
    [InlineData("float-values", "forbid-inf", "boolean:true", "a: .inf\n", 1)]
    [InlineData("float-values", "forbid-inf", "boolean:false", "a: .inf\n", 0)]
    [InlineData("empty-values", "forbid-in-block-mappings", "boolean:false", "a:\n", 0)]
    [InlineData("empty-values", "forbid-in-block-mappings", "boolean:true", "a:\n", 1)]
    [InlineData("empty-values", "forbid-in-flow-mappings", "boolean:false", "{a: }\n", 0)]
    [InlineData("empty-values", "forbid-in-flow-mappings", "boolean:true", "{a: }\n", 1)]
    [InlineData("empty-values", "forbid-in-block-sequences", "boolean:false", "-\n", 0)]
    [InlineData("empty-values", "forbid-in-block-sequences", "boolean:true", "-\n", 1)]
    public void RulesSubsystem_ValueRules_Option_ChangesWhatIsReported(string ruleId, string option, string spec, string text, int expected)
    {
        // Arrange: the rule created through the catalog with one option set
        var parts = spec.Split(':', 2);
        OptionValue value = parts[0] == "list" ? OptionValue.List(parts[1].Split(',')) : OptionValue.Boolean(bool.Parse(parts[1]));
        var rule = RuleCatalog.Create(ruleId, new Dictionary<string, OptionValue> { [option] = value }).Rule!;

        // Act: check the text
        var findings = rule.Check(SourceDocument.Create(text)).ToList();

        // Assert: the option decides how many findings there are
        Assert.Equal(expected, findings.Count);
    }

    /// <summary>
    ///     Validates that the rule for floating-point numbers reports nothing with its default options, because every
    ///     option is off by default.
    /// </summary>
    [Fact]
    public void RulesSubsystem_FloatValuesRule_NoOptions_ReportsNothing()
    {
        // Arrange: a document with every form that an option of the rule can report
        var document = SourceDocument.Create(Yaml.Lines("---", "a: .5", "b: 1e3", "c: .nan", "d: -.inf", "..."));

        // Act: check with the rule created from the catalog without options
        var findings = RuleCatalog.Create("float-values", new Dictionary<string, OptionValue>()).Rule!.Check(document).ToList();

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that the rules for the values of scalars check the tokens before a syntax error and not those after
    ///     it, without throwing.
    /// </summary>
    [Fact]
    public void RulesSubsystem_ValueRules_TextWithSyntaxError_ReportOnlyBeforeFailure()
    {
        // Arrange: a document with one violation of each rule on the lines before a quoted scalar that is never
        // closed; the float rule needs an option
        var document = SourceDocument.Create(Yaml.Lines("a: yes", "b: 010", "c:", "d: .5", "e: 'x"));
        var none = new Dictionary<string, OptionValue>();
        var numeral = new Dictionary<string, OptionValue> { ["require-numeral-before-decimal"] = OptionValue.Boolean(true) };

        // Act: check with each rule created through the catalog
        var truthy = RuleCatalog.Create("truthy", none).Rule!.Check(document).ToList();
        var octal = RuleCatalog.Create("octal-values", none).Rule!.Check(document).ToList();
        var floats = RuleCatalog.Create("float-values", numeral).Rule!.Check(document).ToList();
        var empty = RuleCatalog.Create("empty-values", none).Rule!.Check(document).ToList();

        // Assert: the violations before the error are reported
        Assert.NotNull(document.Tokens.Failure);
        Assert.Equal([new RuleFinding(1, 4, "truthy value should be one of [false, true]")], truthy);
        Assert.Equal([new RuleFinding(2, 7, "forbidden implicit octal value \"010\"")], octal);
        Assert.Equal([new RuleFinding(4, 4, "forbidden decimal missing 0 prefix \".5\"")], floats);
        Assert.Equal([new RuleFinding(3, 3, "empty value in block mapping")], empty);
    }

    /// <summary>
    ///     Validates that the rules for the values of scalars report columns in code points, so that a character
    ///     outside the Basic Multilingual Plane does not shift a finding.
    /// </summary>
    [Fact]
    public void RulesSubsystem_ValueRules_AstralCharacters_ReportCodePointColumns()
    {
        // Arrange: a flow sequence with an emoji before a truthy word, an octal number, and a decimal, and a flow
        // mapping with an emoji key that has an empty value
        var document = SourceDocument.Create(Yaml.Lines("[\U0001F600, yes, 010, .5]", "---", "{\U0001F600: }"));
        var none = new Dictionary<string, OptionValue>();
        var numeral = new Dictionary<string, OptionValue> { ["require-numeral-before-decimal"] = OptionValue.Boolean(true) };

        // Act: check with each rule created through the catalog
        var truthy = RuleCatalog.Create("truthy", none).Rule!.Check(document).ToList();
        var octal = RuleCatalog.Create("octal-values", none).Rule!.Check(document).ToList();
        var floats = RuleCatalog.Create("float-values", numeral).Rule!.Check(document).ToList();
        var empty = RuleCatalog.Create("empty-values", none).Rule!.Check(document).ToList();

        // Assert: each emoji counts as one column
        Assert.Equal([new RuleFinding(1, 5, "truthy value should be one of [false, true]")], truthy);
        Assert.Equal([new RuleFinding(1, 13, "forbidden implicit octal value \"010\"")], octal);
        Assert.Equal([new RuleFinding(1, 15, "forbidden decimal missing 0 prefix \".5\"")], floats);
        Assert.Equal([new RuleFinding(3, 4, "empty value in flow mapping")], empty);
    }

    /// <summary>
    ///     Validates that the edits that the rules for the values of scalars give for their findings fix the document
    ///     that the findings are about: the edited text has no finding of the rule.
    /// </summary>
    [Fact]
    public void RulesSubsystem_ValueRules_Edits_FixTheDocumentThroughCatalog()
    {
        // Arrange: a document with a truthy word, an octal number in both forms, a decimal with an exponent that has
        // no digit before the point, and an empty value; the float rule needs its two options
        var text = Yaml.Lines("---", "a: Yes", "b: 010", "c: .5e1", "d:", "e: 0o7", "...");
        var none = new Dictionary<string, OptionValue>();
        var floatOptions = new Dictionary<string, OptionValue>
        {
            ["require-numeral-before-decimal"] = OptionValue.Boolean(true),
            ["forbid-scientific-notation"] = OptionValue.Boolean(true)
        };
        var truthy = Assert.IsType<TruthyRule>(RuleCatalog.Create("truthy", none).Rule);
        var octal = Assert.IsType<OctalValuesRule>(RuleCatalog.Create("octal-values", none).Rule);
        var floats = Assert.IsType<FloatValuesRule>(RuleCatalog.Create("float-values", floatOptions).Rule);
        var empty = Assert.IsType<EmptyValuesRule>(RuleCatalog.Create("empty-values", none).Rule);

        // Act: apply the edits of each rule to the document
        var truthyText = ApplyEdits(text, truthy.FindValues(SourceDocument.Create(text)));
        var octalText = ApplyEdits(text, octal.FindValues(SourceDocument.Create(text)));
        var floatText = ApplyEdits(text, floats.FindValues(SourceDocument.Create(text)));
        var emptyText = ApplyEdits(text, empty.FindValues(SourceDocument.Create(text)));

        // Assert: each edited text has the canonical form, and no finding of the rule that was fixed
        Assert.Equal(Yaml.Lines("---", "a: true", "b: 010", "c: .5e1", "d:", "e: 0o7", "..."), truthyText);
        Assert.Equal(Yaml.Lines("---", "a: Yes", "b: 8", "c: .5e1", "d:", "e: '0o7'", "..."), octalText);
        Assert.Equal(Yaml.Lines("---", "a: Yes", "b: 010", "c: 5.0", "d:", "e: 0o7", "..."), floatText);
        Assert.Equal(Yaml.Lines("---", "a: Yes", "b: 010", "c: .5e1", "d: null", "e: 0o7", "..."), emptyText);
        Assert.Empty(truthy.Check(SourceDocument.Create(truthyText)));
        Assert.Empty(octal.Check(SourceDocument.Create(octalText)));
        Assert.Empty(floats.Check(SourceDocument.Create(floatText)));
        Assert.Empty(empty.Check(SourceDocument.Create(emptyText)));
    }

    /// <summary>
    ///     Applies the edits of the findings of a value rule to a text, from the last edit to the first; findings of
    ///     one scalar that share an edit apply it once.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="findings">The findings, each with an edit, in document order.</param>
    /// <returns>The edited text.</returns>
    private static string ApplyEdits(string text, IEnumerable<ValueFinding> findings) =>
        findings
            .Select(f => f.Edit!.Value)
            .Distinct()
            .Reverse()
            .Aggregate(text, (current, edit) => current[..edit.StartIndex] + edit.Replacement + current[edit.EndIndex..]);

    /// <summary>
    ///     Validates that the spacing rules report the expected findings on one document that violates each of them.
    /// </summary>
    [Fact]
    public void RulesSubsystem_SpacingRules_OneDocument_EachRuleReportsItsFindings()
    {
        // Arrange: a document with spaces before a colon, after a colon, and after a question mark, a flow sequence
        // with a comma that has a space before it and one without a space after it, and a list with a hyphen that has
        // too many spaces after it
        var text = Yaml.Lines("---", "a  : 1", "b:   2", "?   c", ": 3", "d: [x ,y]", "e:", "  -   z", "...");

        // Act: check with every implemented rule created from the catalog
        var findings = CheckWithImplementedRules(text);

        // Assert: each rule reports its own findings at their positions
        Assert.Equal(
            [
                new RuleFinding(2, 3, "too many spaces before colon"),
                new RuleFinding(3, 5, "too many spaces after colon"),
                new RuleFinding(4, 4, "too many spaces after question mark")
            ],
            findings["colons"]);
        Assert.Equal(
            [new RuleFinding(6, 6, "too many spaces before comma"), new RuleFinding(6, 8, "too few spaces after comma")],
            findings["commas"]);
        Assert.Equal([new RuleFinding(8, 6, "too many spaces after hyphen")], findings["hyphens"]);
    }

    /// <summary>
    ///     Validates that a limit of -1 switches off a spacing check, for each limit of each spacing rule, and that
    ///     the other limits of the rule still apply.
    /// </summary>
    [Theory]
    [InlineData("colons", "max-spaces-before", "a  : 1\nb:  2\n", 1)]
    [InlineData("colons", "max-spaces-after", "a  : 1\nb:  2\n", 1)]
    [InlineData("commas", "max-spaces-before", "[a ,b,  c]\n", 2)]
    [InlineData("commas", "min-spaces-after", "[a ,b,  c]\n", 2)]
    [InlineData("commas", "max-spaces-after", "[a ,b,  c]\n", 2)]
    [InlineData("hyphens", "max-spaces-after", "-  a\n", 0)]
    public void RulesSubsystem_SpacingRules_MinusOne_SwitchesOffThatCheck(string ruleId, string option, string text, int remaining)
    {
        // Arrange: the rule created through the catalog with one limit set to -1
        var options = new Dictionary<string, OptionValue> { [option] = OptionValue.Integer(-1) };
        var rule = RuleCatalog.Create(ruleId, options).Rule!;

        // Act: check a text that violates every limit of the rule once
        var findings = rule.Check(SourceDocument.Create(text)).ToList();

        // Assert: only the findings of the other limits remain
        Assert.Equal(remaining, findings.Count);
    }

    /// <summary>
    ///     Validates that the rules for flow collections report the expected findings on one document that violates
    ///     each of them.
    /// </summary>
    [Fact]
    public void RulesSubsystem_FlowCollectionRules_OneDocument_EachRuleReportsItsFindings()
    {
        // Arrange: a flow mapping with spaces inside, an empty one with a space, a flow sequence with spaces
        // inside, and an empty one with a space
        var text = Yaml.Lines("---", "a: { b: 1 }", "c: { }", "d: [ e ]", "f: [ ]", "...");

        // Act: check with every implemented rule created from the catalog
        var findings = CheckWithImplementedRules(text);

        // Assert: each rule reports its own collections, with its own words
        Assert.Equal(
            [
                new RuleFinding(2, 5, "too many spaces inside braces"),
                new RuleFinding(2, 10, "too many spaces inside braces"),
                new RuleFinding(3, 5, "too many spaces inside empty braces")
            ],
            findings["braces"]);
        Assert.Equal(
            [
                new RuleFinding(4, 5, "too many spaces inside brackets"),
                new RuleFinding(4, 7, "too many spaces inside brackets"),
                new RuleFinding(5, 5, "too many spaces inside empty brackets")
            ],
            findings["brackets"]);
    }

    /// <summary>
    ///     Validates that the rules for flow collections, created through the catalog with the option <c>forbid</c>,
    ///     report the flow collections that the option forbids.
    /// </summary>
    [Fact]
    public void RulesSubsystem_FlowCollectionRules_ForbidOption_ReportsForbiddenCollections()
    {
        // Arrange: a document with a flow mapping and a flow sequence that have content, and an empty one of each,
        // and the two rules created with everything forbidden and with only the collections that have content
        var document = SourceDocument.Create(Yaml.Lines("a: {b: 1}", "c: [d]", "e: {}", "f: []"));
        var all = new Dictionary<string, OptionValue> { ["forbid"] = OptionValue.Boolean(true) };
        var nonEmpty = new Dictionary<string, OptionValue> { ["forbid"] = OptionValue.Text("non-empty") };

        // Act: check the document with both rules and both settings
        var findings = new Dictionary<string, List<RuleFinding>>();
        foreach (var (name, options) in new[] { ("all", all), ("non-empty", nonEmpty) })
        {
            foreach (var id in new[] { "braces", "brackets" })
            {
                findings[$"{name}/{id}"] = [.. RuleCatalog.Create(id, options).Rule!.Check(document)];
            }
        }

        // Assert: with everything forbidden each collection is reported at its opening character; with non-empty only
        // the collections that have content are
        Assert.Equal(
            [new RuleFinding(1, 5, "forbidden flow mapping"), new RuleFinding(3, 5, "forbidden flow mapping")],
            findings["all/braces"]);
        Assert.Equal(
            [new RuleFinding(2, 5, "forbidden flow sequence"), new RuleFinding(4, 5, "forbidden flow sequence")],
            findings["all/brackets"]);
        Assert.Equal([new RuleFinding(1, 5, "forbidden flow mapping")], findings["non-empty/braces"]);
        Assert.Equal([new RuleFinding(2, 5, "forbidden flow sequence")], findings["non-empty/brackets"]);
    }

    /// <summary>
    ///     Validates that a limit of -1 switches off a check of the rules for flow collections, and that for the
    ///     empty collection it means that the limit for the other collections applies.
    /// </summary>
    [Theory]
    [InlineData("braces", "max-spaces-inside", "{ a }\n", 0)]
    [InlineData("braces", "min-spaces-inside", "{ a }\n", 2)]
    [InlineData("braces", "max-spaces-inside-empty", "{ }\n", 1)]
    [InlineData("braces", "min-spaces-inside-empty", "{}\n", 0)]
    [InlineData("brackets", "max-spaces-inside", "[ a ]\n", 0)]
    [InlineData("brackets", "min-spaces-inside", "[ a ]\n", 2)]
    [InlineData("brackets", "max-spaces-inside-empty", "[ ]\n", 1)]
    [InlineData("brackets", "min-spaces-inside-empty", "[]\n", 0)]
    public void RulesSubsystem_FlowCollectionRules_MinusOne_SwitchOffOrInheritTheCheck(string ruleId, string option, string text, int remaining)
    {
        // Arrange: the rule created through the catalog with one limit set to -1
        var options = new Dictionary<string, OptionValue> { [option] = OptionValue.Integer(-1) };
        var rule = RuleCatalog.Create(ruleId, options).Rule!;

        // Act: check a text that violates the limit once or twice
        var findings = rule.Check(SourceDocument.Create(text)).ToList();

        // Assert: the check is off for a limit inside, an empty collection is held to the limit inside instead, and
        // what remains is the upper limit
        Assert.Equal(remaining, findings.Count);
        Assert.All(findings, f => Assert.StartsWith("too many spaces inside", f.Message, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that the comment rules report the expected findings on one document that violates each of them.
    /// </summary>
    [Fact]
    public void RulesSubsystem_CommentRules_OneDocument_EachRuleReportsItsFindings()
    {
        // Arrange: a document with a shebang, an inline comment that is too close, a comment without a starting
        // space, a comment that is indented like neither content, and a comment inside a block scalar
        var text = Yaml.Lines("#!/bin/sh", "---", "a: 1 # c", "#d", "b: |", "  # e", "    x", "  # f", "c: 2", "...");

        // Act: check with every implemented rule created from the catalog
        var findings = CheckWithImplementedRules(text);

        // Assert: each rule reports its own findings, and the shebang and the scalar content are not comments
        Assert.Equal(
            [new RuleFinding(3, 6, "too few spaces before comment: expected 2"), new RuleFinding(4, 2, "missing starting space in comment")],
            findings["comments"]);
        Assert.Empty(findings["comments-indentation"]);
    }

    /// <summary>
    ///     Validates that a minimum of -1 switches off the check of the spaces before a comment, and that the check of
    ///     the starting space remains.
    /// </summary>
    [Fact]
    public void RulesSubsystem_CommentRules_MinusOne_SwitchesOffTheSpacesBeforeComments()
    {
        // Arrange: the rule created through the catalog with the minimum set to -1
        var options = new Dictionary<string, OptionValue> { ["min-spaces-from-content"] = OptionValue.Integer(-1) };
        var rule = RuleCatalog.Create("comments", options).Rule!;

        // Act: check a text with a close comment and a comment without a starting space
        var findings = rule.Check(SourceDocument.Create("a: 1 #c\n")).ToList();

        // Assert: only the starting space is reported
        Assert.Equal([new RuleFinding(1, 7, "missing starting space in comment")], findings);
    }

    /// <summary>
    ///     Validates that the comment rules report a comment that is indented like neither content.
    /// </summary>
    [Fact]
    public void RulesSubsystem_CommentRules_CommentNotIndentedLikeContent_IsReported()
    {
        // Arrange: a comment that is indented more than the entry before it and the entry after it
        var text = Yaml.Lines("---", "a: 1", "  # c", "b: 2", "...");

        // Act: check with every implemented rule created from the catalog
        var findings = CheckWithImplementedRules(text);

        // Assert: the comment indentation rule reports it at the number sign
        Assert.Equal([new RuleFinding(3, 3, "comment not indented like content")], findings["comments-indentation"]);
        Assert.Empty(findings["comments"]);
    }

    /// <summary>
    ///     Validates that the indentation rule, created through the catalog with its defaults, reports the lines that
    ///     are not indented like their level.
    /// </summary>
    [Fact]
    public void RulesSubsystem_IndentationRule_OneDocument_ReportsItsFindings()
    {
        // Arrange: a mapping whose nested key is indented one space too far, a list that is indented as required, and
        // a list that is not indented under a key, in a document with both markers
        var text = Yaml.Lines("---", "a:", "  b:", "     c: 1", "  d:", "    - 5", "f:", "- 6", "...");

        // Act: check with every implemented rule created from the catalog
        var findings = CheckWithImplementedRules(text);

        // Assert: the indentation rule reports the two lines at their first character, and no other rule reports
        Assert.Equal(
            [
                new RuleFinding(4, 6, "wrong indentation: expected 4 but found 5"),
                new RuleFinding(8, 1, "wrong indentation: expected 2 but found 0")
            ],
            findings["indentation"]);
        Assert.All(findings.Where(f => f.Key != "indentation"), f => Assert.Empty(f.Value));
    }

    /// <summary>
    ///     Validates that the option <c>indent-sequences</c>, set through the catalog, changes which sequences under a
    ///     key the indentation rule reports.
    /// </summary>
    [Theory]
    [InlineData("true", "4:1 expected 2 but found 0")]
    [InlineData("false", "2:3 expected 0 but found 2")]
    [InlineData("whatever", "")]
    [InlineData("consistent", "4:1 expected 2 but found 0")]
    public void RulesSubsystem_IndentationRule_IndentSequencesOption_ChangesWhatIsReported(string value, string expected)
    {
        // Arrange: a sequence that is indented, then one that is not, and the rule created through the catalog with
        // the option
        OptionValue option = value is "true" or "false" ? OptionValue.Boolean(value == "true") : OptionValue.Text(value);
        var rule = RuleCatalog.Create("indentation", new Dictionary<string, OptionValue> { ["indent-sequences"] = option }).Rule!;
        var document = SourceDocument.Create(Yaml.Lines("a:", "  - x", "b:", "- y"));

        // Act: check the document
        var findings = rule.Check(document).Select(f => $"{f.Line}:{f.Column} {f.Message["wrong indentation: ".Length..]}");

        // Assert: the findings of the option
        Assert.Equal(expected, string.Join("|", findings));
    }

    /// <summary>
    ///     Validates that the option <c>check-multi-line-strings</c>, set through the catalog, makes the indentation rule
    ///     check the continuation lines of scalars.
    /// </summary>
    [Theory]
    [InlineData(true, "3:4 expected 2 but found 3|5:3 expected 4 but found 2")]
    [InlineData(false, "")]
    public void RulesSubsystem_IndentationRule_CheckMultiLineStringsOption_ChecksContinuationLines(bool value, string expected)
    {
        // Arrange: a literal scalar and a single-quoted scalar with a wrongly indented continuation line each, and the
        // rule created through the catalog with the option
        var rule = RuleCatalog.Create(
            "indentation",
            new Dictionary<string, OptionValue> { ["check-multi-line-strings"] = OptionValue.Boolean(value) }).Rule!;
        var document = SourceDocument.Create(Yaml.Lines("a: |", "  x", "   y", "b: 'p", "  q'"));

        // Act: check the document
        var findings = rule.Check(document).Select(f => $"{f.Line}:{f.Column} {f.Message["wrong indentation: ".Length..]}");

        // Assert: the continuation lines are reported only when the option is true
        Assert.Equal(expected, string.Join("|", findings));
    }

    /// <summary>
    ///     Validates that the rule created through the catalog gives the expected indentation of every line, for a
    ///     caller that re-indents a document.
    /// </summary>
    [Fact]
    public void RulesSubsystem_IndentationRule_ExpectedIndentation_ListsEveryLine()
    {
        // Arrange: the rule created through the catalog with two spaces, and a document with one line that is too far
        var rule = Assert.IsType<IndentationRule>(
            RuleCatalog.Create("indentation", new Dictionary<string, OptionValue> { ["spaces"] = OptionValue.Integer(2) }).Rule);
        var document = SourceDocument.Create(Yaml.Lines("a:", "    b: 1", "c: 2"));

        // Act: compute the expected indentation
        var lines = rule.GetExpectedIndentation(document);

        // Assert: every line is listed with what it has and what it should have
        Assert.Equal(
            [
                new IndentationRule.IndentedLine(1, 0, 0, false),
                new IndentationRule.IndentedLine(2, 4, 2, false),
                new IndentationRule.IndentedLine(3, 0, 0, false)
            ],
            lines);
    }

    /// <summary>
    ///     Validates that the rules that read tokens do not throw on a document with a syntax error and report
    ///     only on the tokens that were read before it.
    /// </summary>
    [Fact]
    public void RulesSubsystem_TokenRules_OnTextWithSyntaxError_DoNotThrowAndStopAtFailure()
    {
        // Arrange: a document without start marker, with spaces before a colon on its first line, and whose last
        // line has a quoted scalar that is never closed
        var text = Yaml.Lines("a  : 1 #c", "b: 2", "c: 'x");

        // Act: check with every implemented rule created from the catalog
        var findings = CheckWithImplementedRules(text);

        // Assert: the start marker and the spaces are reported, and no end marker is reported because the stream
        // never ended
        Assert.Equal([new RuleFinding(1, 1, "missing document start \"---\"")], findings["document-start"]);
        Assert.Equal([new RuleFinding(1, 3, "too many spaces before colon")], findings["colons"]);
        Assert.Equal(
            [new RuleFinding(1, 8, "too few spaces before comment: expected 2"), new RuleFinding(1, 9, "missing starting space in comment")],
            findings["comments"]);
        Assert.Empty(findings["document-end"]);
    }

    /// <summary>
    ///     Validates that the rules for anchors, keys, and quoted strings report the expected findings on one document
    ///     that violates each of them.
    /// </summary>
    [Fact]
    public void RulesSubsystem_KeyAndStringRules_OneDocument_EachRuleReportsItsFindings()
    {
        // Arrange: a plain string, an alias that no anchor declares, and a key that repeats after a key that sorts later
        var text = Yaml.Lines("---", "b: v", "a: *y", "a: 'w'", "...");

        // Act: check with every implemented rule created from the catalog
        var findings = CheckWithImplementedRules(text);

        // Assert: each rule reports its own findings, with its own words
        Assert.Equal([new RuleFinding(2, 4, "string value is not quoted with any quotes")], findings["quoted-strings"]);
        Assert.Equal([new RuleFinding(3, 4, "found undeclared alias \"y\"")], findings["anchors"]);
        Assert.Equal([new RuleFinding(4, 1, "duplication of key \"a\" in mapping")], findings["key-duplicates"]);
        Assert.Equal(
            [
                new RuleFinding(3, 1, "wrong ordering of key \"a\" in mapping"),
                new RuleFinding(4, 1, "wrong ordering of key \"a\" in mapping")
            ],
            findings["key-ordering"]);
    }

    /// <summary>
    ///     Validates that the rules for anchors, keys, and quoted strings, created through the catalog with their options,
    ///     report what the options ask for.
    /// </summary>
    [Fact]
    public void RulesSubsystem_KeyAndStringRules_WithOptions_ReportWhatTheOptionsAskFor()
    {
        // Arrange: repeated and unused anchors, a repeated merge key, keys of which one is ignored, and a plain key
        var document = SourceDocument.Create(Yaml.Lines("---", "name: &x v", "c: &x w", "<<: *x", "<<: *x", "b: 1"));
        RuleCreation Create(string id, params (string Name, OptionValue Value)[] options) =>
            RuleCatalog.Create(id, options.ToDictionary(o => o.Name, o => o.Value));

        // Act: check with each rule and options that are not the defaults
        var anchors = Create("anchors", ("forbid-duplicated-anchors", OptionValue.Boolean(true)), ("forbid-unused-anchors", OptionValue.Boolean(true)));
        var keys = Create("key-duplicates", ("forbid-duplicated-merge-keys", OptionValue.Boolean(true)));
        var ordering = Create("key-ordering", ("ignored-keys", OptionValue.List(["^name$", "^<<$"])));
        var strings = Create("quoted-strings", ("check-keys", OptionValue.Boolean(true)), ("required", OptionValue.Text("only-when-needed")));

        // Assert: the repeated anchor is reported once and the used one is not unused, the merge key repeats, the
        // ignored keys do not count, and nothing is redundantly quoted
        Assert.Equal([new RuleFinding(3, 4, "found duplicated anchor \"x\"")], anchors.Rule!.Check(document));
        Assert.Equal([new RuleFinding(5, 1, "duplication of key \"<<\" in mapping")], keys.Rule!.Check(document));
        Assert.Equal([new RuleFinding(6, 1, "wrong ordering of key \"b\" in mapping")], ordering.Rule!.Check(document));
        Assert.Empty(strings.Rule!.Check(document));
    }

    /// <summary>
    ///     Validates that, with quotes only where they are needed, the rule created through the catalog reports the quotes
    ///     of strings that keep their value without quotes and keeps the quotes of those that do not.
    /// </summary>
    [Fact]
    public void RulesSubsystem_QuotedStrings_OnlyWhenNeeded_ReportsOnlyRedundantQuotes()
    {
        // Arrange: strings that do not need their quotes, strings that look like a number or a boolean, an empty string,
        // a string with a leading space, and a string with a comma in a flow sequence
        var document = SourceDocument.Create(Yaml.Lines(
            "---", "a: 'x'", "b: '1'", "c: 'yes'", "d: 'x y'", "e: ''", "f: [ 'p', 'a,b' ]", "g: ' lead'"));
        var options = new Dictionary<string, OptionValue> { ["required"] = OptionValue.Text("only-when-needed") };

        // Act: check with the rule created from the catalog
        var findings = RuleCatalog.Create("quoted-strings", options).Rule!.Check(document).ToList();

        // Assert: only the three strings that load the same without quotes are reported
        Assert.Equal(
            [
                new RuleFinding(2, 4, "string value is redundantly quoted with any quotes"),
                new RuleFinding(5, 4, "string value is redundantly quoted with any quotes"),
                new RuleFinding(7, 6, "string value is redundantly quoted with any quotes")
            ],
            findings);
    }

    /// <summary>
    ///     Validates that the rules for anchors, keys, and quoted strings reject through the catalog the combinations of
    ///     options that cannot be used together, and a pattern that is not a regular expression.
    /// </summary>
    [Theory]
    [InlineData("quoted-strings", "required", "true", "extra-required")]
    [InlineData("quoted-strings", "required", "true", "extra-allowed")]
    [InlineData("quoted-strings", "required", "false", "extra-allowed")]
    public void RulesSubsystem_KeyAndStringRules_UnusableOptionCombination_IsReportedWithOptionName(
        string ruleId,
        string modeOption,
        string mode,
        string patternOption)
    {
        // Arrange: a mode of the option required and a pattern option that the mode cannot use
        var options = new Dictionary<string, OptionValue>
        {
            [modeOption] = OptionValue.Boolean(bool.Parse(mode)),
            [patternOption] = OptionValue.List(["x"])
        };

        // Act: create the rule through the catalog
        var creation = RuleCatalog.Create(ruleId, options);

        // Assert: no rule, and the single problem names the pattern option
        Assert.Null(creation.Rule);
        Assert.Equal(patternOption, Assert.Single(creation.Problems).OptionName);
    }

    /// <summary>
    ///     Validates that line feed and carriage return line feed endings give the same findings.
    /// </summary>
    [Fact]
    public void RulesSubsystem_TokenRules_CrlfAndLf_GiveSameFindings()
    {
        // Arrange: the same documents with both line endings
        string[][] documents =
        [
            ["a: 1", "---", "b: 2"],
            ["---", "a: 1", "...", "---", "b: 2", "..."],
            ["---", "a  : 1", "b: [x,y]", "c:", "  -   z", "..."],
            ["---", "a: { b }", "c: [ d ]", "e: { }", "..."],
            ["---", "a: 1 #c", "# d", "  # e", "b: 2", "..."],
            ["---", "a: yes", "b: 010", "c: 0o7", "d:", "e: [x, 1]", "..."],
            ["---", "a: &x 1", "a: *y", "c: v", "..."]
        ];
        string[] tokenRules =
        [
            "braces", "brackets", "colons", "commas", "comments", "comments-indentation", "hyphens", "indentation",
            "document-start", "document-end", "truthy", "octal-values", "empty-values", "anchors", "key-duplicates",
            "key-ordering", "quoted-strings"
        ];

        foreach (var lines in documents)
        {
            // Act: check each with the token rules
            var lf = CheckWithImplementedRules(Yaml.Lines(lines));
            var crlf = CheckWithImplementedRules(Yaml.LinesCrlf(lines));

            // Assert: the token rules report the same findings
            Assert.All(tokenRules, id => Assert.Equal(lf[id], crlf[id]));
        }
    }

    /// <summary>
    ///     Validates that the token view and the line view of one document agree: every token starts at the line
    ///     and column that the line view gives for its offset, and the text between two tokens is what the text
    ///     holds there.
    /// </summary>
    [Fact]
    public void RulesSubsystem_TokenView_Document_ReportsTokensWithPositionsOfTheLineView()
    {
        // Arrange: a document with a flow collection, an astral character, and carriage return line endings
        var document = SourceDocument.Create(Yaml.LinesCrlf("a:   \"\U0001F600\"", "b: [x,  y]"));

        // Act: read the token view
        var stream = document.Tokens;
        var value = stream.Tokens.First(t => t.Kind == TokenKind.Value);
        var next = stream.Tokens[stream.Tokens.ToList().IndexOf(value) + 1];

        // Assert: every token position is the position that the document gives for its offset
        Assert.All(stream.Tokens, t =>
        {
            Assert.Equal(document.GetPosition(t.Start.Index), t.Start);
            Assert.Equal(document.GetPosition(t.End.Index), t.End);
        });

        // Assert: the characters between the value indicator and the next token are the three spaces
        Assert.Equal("   ", document.Text[value.End.Index..next.Start.Index]);
        Assert.Equal(3, next.Start.Index - value.End.Index);

        // Assert: the offsets address the characters of the text, whatever the line ending
        Assert.Equal(":", document.Text[value.Start.Index..value.End.Index]);
        var flowEntry = stream.Tokens.Single(t => t.Kind == TokenKind.FlowEntry);
        Assert.Equal(",", document.Text[flowEntry.Start.Index..flowEntry.End.Index]);
        Assert.Equal((2, 6), (flowEntry.Start.Line, flowEntry.Start.Column));
    }

    /// <summary>
    ///     Validates that the comments of a document come with their text, their position, and the tokens around
    ///     them, and that a number sign inside a scalar is not a comment.
    /// </summary>
    [Fact]
    public void RulesSubsystem_TokenView_Comments_ReportTextAndSurroundingTokens()
    {
        // Arrange: a comment on its own line, a trailing comment, a number sign in a scalar, and a block scalar
        var document = SourceDocument.Create(Yaml.Lines(
            "# leading", "a: 'x # y'  # trailing", "b: | # header", "  text # not a comment", "# after"));

        // Act: read the token view
        var stream = document.Tokens;

        // Assert: the texts of the comments, without the number signs inside the scalars and the header
        Assert.Equal(["# leading", "# trailing", "# after"], stream.Comments.Select(c => c.Text));

        // Assert: every comment lies between its tokens, in the text and in the token order
        Assert.All(stream.Comments, c =>
        {
            Assert.True(stream.Tokens[c.TokenBefore].Start.Index <= c.Start.Index);
            Assert.True(c.TokenAfter >= stream.Tokens.Count || c.Start.Index < stream.Tokens[c.TokenAfter].Start.Index);
            Assert.Equal(c.Text, document.Text[c.Start.Index..c.End.Index]);
        });

        // Assert: the trailing comment has content before it and the last one follows a block scalar
        Assert.Equal([false, true, false], stream.Comments.Select(c => c.IsInline));
        Assert.Equal([false, false, true], stream.Comments.Select(c => c.FollowsBlockScalar));
    }

    /// <summary>
    ///     Validates that text which PyYAML rejects and the YAML reader accepts is handled as yamllint does: a tab after
    ///     a value stops the token view like a scanner failure, and a bare document after a document end marker is a
    ///     parser failure that leaves the tokens whole.
    /// </summary>
    [Fact]
    public void RulesSubsystem_PyYamlStrictness_TabAfterValue_StopsTokensAndBareDocumentKeepsThem()
    {
        // Arrange: a mapping with a tab after a value, and two documents without a start marker for the second
        var tabbed = SourceDocument.Create(Yaml.Lines("# top", "a: 1", "b: 2\t", "c: 3"));
        var bare = SourceDocument.Create(Yaml.Lines("a: 1", "...", "b: 2"));

        // Act: read the token views and ask for the failures of the parser
        var tabStream = tabbed.Tokens;
        var bareFailure = PyYamlStrictness.FindParserFailure(bare);

        // Assert: the tab is a scanner failure and the tokens end before it; the bare document is a parser failure
        // at its first token, and the token view of that text has no failure
        Assert.NotNull(tabStream.Failure);
        Assert.NotNull(bareFailure);
        Assert.Multiple(
            () => Assert.Equal((3, 5), (tabStream.Failure.Position.Line, tabStream.Failure.Position.Column)),
            () => Assert.All(tabStream.Tokens, token => Assert.True(token.Start.Index < tabStream.Failure.Position.Index)),
            () => Assert.Equal(["# top"], tabStream.Comments.Select(c => c.Text)),
            () => Assert.Equal((3, 1), (bareFailure.Position.Line, bareFailure.Position.Column)),
            () => Assert.Null(bare.Tokens.Failure));
    }

    /// <summary>
    ///     Validates that a document with a syntax error still has the tokens before the error, with the failure
    ///     and the limit of the tokens that may be checked.
    /// </summary>
    [Fact]
    public void RulesSubsystem_TokenView_TextWithSyntaxError_KeepsTokensBeforeFailure()
    {
        // Arrange: a document with a quoted scalar that is never closed, after a comment and some content
        var document = SourceDocument.Create(Yaml.Lines("# top", "a: 1", "b: 2", "c: 'x"));

        // Act: read the token view, which must not throw
        var stream = document.Tokens;

        // Assert: the failure is at the quote and the tokens before it are kept
        Assert.NotNull(stream.Failure);
        Assert.Equal((4, 4), (stream.Failure.Position.Line, stream.Failure.Position.Column));
        Assert.Contains(stream.Tokens, t => t.Kind == TokenKind.Scalar && t.Start.Line == 3);

        // Assert: only the tokens that are followed by two more tokens may be checked, and the comment before them is kept
        Assert.Equal(stream.Tokens.Count - 2, stream.CheckedCount);
        Assert.Equal(["# top"], stream.Comments.Select(c => c.Text));
    }

    /// <summary>
    ///     Validates that the fix of every fixable rule, created through the catalog, has the findings of the rule, edits that
    ///     remove them, and keeps the data that the text loads to.
    /// </summary>
    /// <param name="ruleId">The rule.</param>
    /// <param name="text">A text that the rule reports and fixes with its default options.</param>
    [Theory]
    [InlineData("trailing-spaces", "a: 1   \nb: 2\t\n")]
    [InlineData("new-line-at-end-of-file", "a: 1")]
    [InlineData("new-lines", "a: 1\r\nb: 2\r\n")]
    [InlineData("empty-lines", "a: 1\n\n\n\n\nb: 2\n")]
    [InlineData("line-length", "# word word word word word word word word word word word word word word word word word word word word\n")]
    [InlineData("document-start", "a: 1\n")]
    [InlineData("document-end", "a: 1\n")]
    [InlineData("colons", "a  :   1\n")]
    [InlineData("commas", "a: [1 ,2]\n")]
    [InlineData("hyphens", "-    a\n-   b\n")]
    [InlineData("indentation", "a:\n    b:\n      c: 1\nd:\n- e\n")]
    [InlineData("braces", "a: {  b: 1  }\n")]
    [InlineData("brackets", "a: [  1, 2  ]\n")]
    [InlineData("comments", "a: 1 # c\n#bad\n")]
    [InlineData("comments-indentation", "a: 1\n  # indented\nb: 2\n")]
    [InlineData("truthy", "a: yes\nb: Off\n")]
    [InlineData("octal-values", "a: 010\nb: 0o10\n")]
    [InlineData("empty-values", "a:\nb: {c: }\nd:\n  -\n")]
    [InlineData("key-ordering", "b: 1\na: 2\n")]
    [InlineData("quoted-strings", "a: b\nc: \"d\"\n")]
    public void RulesSubsystem_FixableRules_FixRemovesTheFindingsAndKeepsTheData(string ruleId, string text) =>
        AssertFixRemovesTheFindingsAndKeepsTheData(ruleId, text, new Dictionary<string, OptionValue>());

    /// <summary>
    ///     Validates that the fix of the unsafe rules is applied only with the unsafe fixes: a default fixing run leaves
    ///     the text and reports the problems as fixable only with the unsafe fixes, and a run with the unsafe fixes
    ///     rewrites the text while keeping what a YAML 1.1 loader reads.
    /// </summary>
    [Theory]
    [InlineData("truthy", "a: yes\nb: Off\n", "a: true\nb: false\n")]
    [InlineData("octal-values", "a: 010\n", "a: 8\n")]
    [InlineData("float-values", "a: .5\n", "a: 0.5\n", "require-numeral-before-decimal")]
    [InlineData("key-ordering", "b: 1\na: 2\n", "a: 2\nb: 1\n")]
    public void RulesSubsystem_UnsafeRules_AreFixedOnlyWithUnsafeFixes(string ruleId, string text, string expected, string? option = null)
    {
        // Arrange: settings that enable only the rule, with the option that makes it report the text
        var settings = option is null
            ? FixSupport.Only(ruleId)
            : FixSupport.Only(ruleId, RuleFixing.Bool(option, true));

        // Act: fix by default and with the unsafe fixes
        var byDefault = YamlFixer.FixText(text, "a.yaml", settings);
        var withUnsafe = YamlFixer.FixText(text, "a.yaml", settings, new FixOptions { UnsafeFixes = true });

        // Assert: the default run changes nothing and says what could fix it; the unsafe run fixes it
        Assert.Multiple(
            () => Assert.Equal(text, byDefault.FixedText),
            () => Assert.Empty(byDefault.AppliedFixes),
            () => Assert.NotEmpty(byDefault.RemainingProblems),
            () => Assert.All(byDefault.RemainingProblems, problem => Assert.False(problem.Fixable)),
            () => Assert.All(byDefault.RemainingProblems, problem => Assert.True(problem.UnsafeFixable)),
            () => Assert.Equal(expected, withUnsafe.FixedText),
            () => Assert.Empty(withUnsafe.RemainingProblems));
    }

    /// <summary>
    ///     Validates the same for the rules whose findings need an option that the defaults leave off.
    /// </summary>
    /// <param name="ruleId">The rule.</param>
    /// <param name="text">A text that the rule reports and fixes with the option on.</param>
    /// <param name="option">The boolean option that is switched on.</param>
    [Theory]
    [InlineData("float-values", "a: .5\n", "require-numeral-before-decimal")]
    [InlineData("float-values", "a: 1.5e-3\n", "forbid-scientific-notation")]
    [InlineData("anchors", "a: &x 1\nb: &x 2\nc: *x\n", "forbid-duplicated-anchors")]
    [InlineData("anchors", "a: &x 1\nb: 2\n", "forbid-unused-anchors")]
    public void RulesSubsystem_FixableRulesWithOptions_FixRemovesTheFindingsAndKeepsTheData(string ruleId, string text, string option) =>
        AssertFixRemovesTheFindingsAndKeepsTheData(ruleId, text, new Dictionary<string, OptionValue> { [option] = OptionValue.Boolean(true) });

    /// <summary>
    ///     Checks that the fix of a rule created through the catalog has the findings of the rule, edits that remove
    ///     them, and keeps the data that the text loads to.
    /// </summary>
    /// <param name="ruleId">The rule.</param>
    /// <param name="text">A text that the rule reports and fixes.</param>
    /// <param name="options">The options of the rule.</param>
    private static void AssertFixRemovesTheFindingsAndKeepsTheData(string ruleId, string text, Dictionary<string, OptionValue> options)
    {
        // Arrange: the rule created through the catalog and the document that it reports
        var rule = Assert.IsType<IFixableRule>(RuleCatalog.Create(ruleId, options).Rule, exactMatch: false);
        var document = SourceDocument.Create(text);

        // Act: analyze the document and apply the edits of all fixes
        var fixes = rule.Analyze(document, FixContext.For(document)).ToList();
        var fixedText = TextEditor.Apply(text, fixes.SelectMany(fix => fix.Edits));

        // Assert: every finding of the rule has a fix, the rule reports nothing after the fix, and the data is the same
        var before = DataSnapshot.TryRead(text);
        var after = DataSnapshot.TryRead(fixedText);
        var sameData = before is not null && after is not null && before.IsEquivalentTo(after, rule.Relaxation);
        Assert.NotEmpty(fixes);
        Assert.Multiple(
            () => Assert.Equal(rule.Check(document), fixes.Select(fix => fix.Finding)),
            () => Assert.All(fixes, fix => Assert.True(fix.IsFixable)),
            () => Assert.Empty(rule.Check(SourceDocument.Create(fixedText))),
            () => Assert.True(sameData));
    }

    /// <summary>
    ///     Validates that the fix of the line-length rule, created through the catalog, shortens the plain value and the
    ///     folded paragraph in their style, and leaves the literal line, the key, and the line with a comment behind it
    ///     without edits and with a reason.
    /// </summary>
    [Fact]
    public void RulesSubsystem_LineLengthFix_KeepsHowValuesAreWrittenAndExplainsTheRest()
    {
        // Arrange: the rule with a limit of 20 and a document with one long line of each kind
        var rule = Assert.IsType<IFixableRule>(
            RuleCatalog.Create("line-length", new Dictionary<string, OptionValue> { ["max"] = OptionValue.Integer(20) }).Rule,
            exactMatch: false);
        var text = Yaml.Lines(
            "plain: aaa bbb ccc ddd eee fff",
            "folded: >",
            "  aaa bbb ccc ddd eee fff",
            "literal: |",
            "  aaa bbb ccc ddd eee fff",
            "the key of this mapping: 1",
            "commented: aaa # bbb ccc ddd");
        var document = SourceDocument.Create(text);

        // Act: analyze the document and apply the edits of all fixes
        var fixes = rule.Analyze(document, FixContext.For(document)).ToList();
        var fixedText = TextEditor.Apply(text, fixes.SelectMany(fix => fix.Edits));

        // Assert: the plain value and the folded paragraph are fixed, the rest has a reason, and the data is the same
        var before = DataSnapshot.TryRead(text);
        var after = DataSnapshot.TryRead(fixedText);
        Assert.Multiple(
            () => Assert.Equal([1, 3, 5, 6, 7], fixes.Select(fix => fix.Finding.Line)),
            () => Assert.Equal([true, true, false, false, false], fixes.Select(fix => fix.IsFixable)),
            () => Assert.Equal(
                [null, null, LineWrapPlanner.ReasonLiteral, LineWrapPlanner.ReasonKey, LineWrapPlanner.ReasonCommentOnly],
                fixes.Select(fix => fix.Reason)),
            () => Assert.Contains("folded: >\n  aaa bbb ccc ddd\n  eee fff\n", fixedText, StringComparison.Ordinal),
            () => Assert.Contains("literal: |\n  aaa bbb ccc ddd eee fff\n", fixedText, StringComparison.Ordinal),
            () => Assert.True(before is not null && after is not null && before.IsEquivalentTo(after, DataRelaxation.None)));
    }

    /// <summary>
    ///     Validates that a finding that a fixable rule leaves to the user, such as a forbidden flow collection, is reported
    ///     without edits.
    /// </summary>
    [Fact]
    public void RulesSubsystem_FixableRules_ForbiddenFlowCollection_IsReportedWithoutFix()
    {
        // Arrange: the rules for braces and brackets created through the catalog with the option that forbids them
        var options = new Dictionary<string, OptionValue> { ["forbid"] = OptionValue.Boolean(true) };
        var document = SourceDocument.Create("a: {b: 1}\nc: [1, 2]\n");

        // Act: analyze the document with both rules
        var braces = Assert.IsType<IFixableRule>(RuleCatalog.Create("braces", options).Rule, exactMatch: false).Analyze(document, FixContext.For(document)).ToList();
        var brackets = Assert.IsType<IFixableRule>(RuleCatalog.Create("brackets", options).Rule, exactMatch: false).Analyze(document, FixContext.For(document)).ToList();

        // Assert: each rule reports its collection and has no fix for it
        Assert.Multiple(
            () => Assert.Equal(1, Assert.Single(braces).Finding.Line),
            () => Assert.Equal(2, Assert.Single(brackets).Finding.Line),
            () => Assert.All(braces.Concat(brackets), fix => Assert.False(fix.IsFixable)));
    }

    /// <summary>
    ///     Validates that every implemented rule states a fixability exactly when it implements the fixable contract, and that
    ///     the catalog reports the same value.
    /// </summary>
    [Fact]
    public void RulesSubsystem_ImplementedRules_FixabilityMatchesTheContract()
    {
        // Arrange: every implemented rule, created through the catalog with its defaults
        var rules = RuleCatalog.ImplementedRuleIds
            .Select(id => (Id: id, Rule: RuleCatalog.Create(id, new Dictionary<string, OptionValue>()).Rule))
            .ToList();

        // Act: ask the catalog for the fixability of each
        var fixabilities = rules.Select(r => (r.Id, r.Rule, Fixability: RuleCatalog.GetFixability(r.Id))).ToList();

        // Assert: a rule that has a fix says partial or full, every other rule says none
        Assert.Multiple(
            () => Assert.NotEmpty(fixabilities),
            () => Assert.All(fixabilities, f => Assert.Equal(f.Rule is IFixableRule, f.Fixability != RuleFixability.None)),
            () => Assert.Equal(RuleFixability.None, RuleCatalog.GetFixability("syntax")));
    }
}
