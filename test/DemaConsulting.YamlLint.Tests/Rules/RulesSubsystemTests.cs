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
}
