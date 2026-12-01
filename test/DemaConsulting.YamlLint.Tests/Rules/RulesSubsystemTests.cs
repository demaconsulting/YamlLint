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
    }

    /// <summary>
    ///     Validates that the implemented rules are independent of each other: a document that violates one
    ///     rule is clean for all the others.
    /// </summary>
    [Fact]
    public void RulesSubsystem_ImplementedRules_SingleViolation_OnlyThatRuleReports()
    {
        // Arrange: five documents, each with exactly one kind of violation
        var documents = new Dictionary<string, string>
        {
            ["trailing-spaces"] = Yaml.Lines("a: 1 ", "b: 2"),
            ["new-line-at-end-of-file"] = Yaml.LinesWithoutFinalNewline("a: 1", "b: 2"),
            ["new-lines"] = Yaml.LinesCrlf("a: 1", "b: 2"),
            ["line-length"] = Yaml.Lines("a: 1", "a " + new string('b', 79)),
            ["empty-lines"] = Yaml.Lines("a: 1", string.Empty, string.Empty, string.Empty, "b: 2")
        };

        // Act: check each document with every implemented rule
        var results = documents.ToDictionary(d => d.Key, d => CheckWithImplementedRules(d.Value));

        // Assert: exactly the rule of the document reports
        foreach (var (violated, byRule) in results)
        {
            Assert.All(byRule, r => Assert.Equal(r.Key == violated, r.Value.Count > 0));
        }
    }
}
