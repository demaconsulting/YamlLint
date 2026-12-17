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

namespace DemaConsulting.YamlLint.Tests.Rules;

/// <summary>
///     Unit tests for <see cref="RuleCatalog"/>, <see cref="RuleCreation"/>, and <see cref="RuleDescriptor"/>.
/// </summary>
public class RuleCatalogTests
{
    /// <summary>
    ///     The 23 rule names that yamllint defines.
    /// </summary>
    private static readonly string[] YamllintRuleNames =
    [
        "anchors", "braces", "brackets", "colons", "commas", "comments", "comments-indentation", "document-end",
        "document-start", "empty-lines", "empty-values", "float-values", "hyphens", "indentation", "key-duplicates",
        "key-ordering", "line-length", "new-line-at-end-of-file", "new-lines", "octal-values", "quoted-strings",
        "trailing-spaces", "truthy"
    ];

    /// <summary>
    ///     A rule that reports a finding on every line, so that tests can see that it was created and used.
    /// </summary>
    private sealed class MarkerRule : ILintRule
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="MarkerRule"/> class.
        /// </summary>
        /// <param name="id">The rule identifier.</param>
        public MarkerRule(string id) => Id = id;

        /// <inheritdoc/>
        public string Id { get; }

        /// <inheritdoc/>
        public IEnumerable<RuleFinding> Check(SourceDocument document) =>
            document.Lines.Select(line => new RuleFinding(line.Number, 1, "marker"));
    }

    /// <summary>
    ///     Builds a descriptor for a rule that accepts only the option <c>max</c> as an integer.
    /// </summary>
    /// <param name="id">The rule identifier.</param>
    /// <returns>The descriptor.</returns>
    private static RuleDescriptor MarkerDescriptor(string id) =>
        new(id, options =>
        {
            var reader = new OptionReader(options, "max");
            _ = reader.ReadInteger("max", 80);
            return RuleCreation.FromReader(reader, () => new MarkerRule(id));
        });

    /// <summary>
    ///     Validates that the catalog lists all 23 yamllint rule names in ordinal order.
    /// </summary>
    [Fact]
    public void RuleCatalog_RuleIds_AllYamllintRules_ListsAll23InOrdinalOrder()
    {
        // Arrange: the documented yamllint rule names

        // Act: read the catalog list
        var ids = RuleCatalog.RuleIds;

        // Assert: 23 names, equal to the documented ones, in ordinal order
        Assert.Equal(23, ids.Count);
        Assert.Equal(YamllintRuleNames, ids);
        Assert.Equal(ids.Order(StringComparer.Ordinal), ids);
        Assert.Equal(ids.Count, ids.Distinct(StringComparer.Ordinal).Count());
    }

    /// <summary>
    ///     Validates that every implemented rule is a known rule and the lists are consistent.
    /// </summary>
    [Fact]
    public void RuleCatalog_ImplementedRuleIds_AreSubsetOfKnown()
    {
        // Arrange: the implemented ids and the descriptors behind them

        // Act: read both lists
        var implemented = RuleCatalog.ImplementedRuleIds;
        var descriptorIds = RuleCatalog.Descriptors.Select(d => d.Id).ToList();

        // Assert: every implemented id is known, ids are unique and ordered, and they match the descriptors
        Assert.All(implemented, id => Assert.True(RuleCatalog.IsKnown(id), id));
        Assert.All(implemented, id => Assert.True(RuleCatalog.IsImplemented(id), id));
        Assert.Equal(implemented.Count, implemented.Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(implemented.Order(StringComparer.Ordinal), implemented);
        Assert.Equal(descriptorIds.Order(StringComparer.Ordinal), implemented);
        Assert.Equal(descriptorIds.Count, descriptorIds.Distinct(StringComparer.Ordinal).Count());
    }

    /// <summary>
    ///     Validates that the lists of the catalog cannot be changed by casting them to a mutable collection.
    /// </summary>
    /// <param name="implementedOnly">Whether to test the implemented list rather than the full list.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RuleCatalog_Lists_CastToMutableCollection_CannotChangeCatalog(bool implementedOnly)
    {
        // Arrange: the list and a copy of its content
        var list = implementedOnly ? RuleCatalog.ImplementedRuleIds : RuleCatalog.RuleIds;
        var before = list.ToArray();

        // Act: try to change the list through every mutable interface it offers
        Assert.IsNotType<string[]>(list);
        var asList = Assert.IsType<IList<string>>(list, exactMatch: false);
        Assert.True(asList.IsReadOnly);
        Assert.Throws<NotSupportedException>(() => asList[0] = "changed");
        Assert.Throws<NotSupportedException>(() => asList.Add("extra"));

        // Assert: the catalog is unchanged
        Assert.Equal(before, implementedOnly ? RuleCatalog.ImplementedRuleIds : RuleCatalog.RuleIds);
        Assert.False(RuleCatalog.IsKnown("changed"));
        Assert.False(RuleCatalog.IsKnown("extra"));
    }

    /// <summary>
    ///     Validates that concurrent readers of the catalog all see the same lists.
    /// </summary>
    [Fact]
    public void RuleCatalog_Lists_ConcurrentReaders_SeeSameContent()
    {
        // Arrange: the expected content
        var expected = RuleCatalog.RuleIds.ToArray();
        var expectedImplemented = RuleCatalog.ImplementedRuleIds.ToArray();

        // Act: read from many threads at once
        var results = Enumerable.Range(0, 32)
            .AsParallel()
            .Select(_ => (RuleCatalog.RuleIds.ToArray(), RuleCatalog.ImplementedRuleIds.ToArray()))
            .ToList();

        // Assert: every reader saw the expected content
        Assert.All(results, r =>
        {
            Assert.Equal(expected, r.Item1);
            Assert.Equal(expectedImplemented, r.Item2);
        });
    }

    /// <summary>
    ///     Validates that each known name is known and an unknown, differently cased, or null name is not.
    /// </summary>
    [Theory]
    [InlineData("line-length", true)]
    [InlineData("trailing-spaces", true)]
    [InlineData("truthy", true)]
    [InlineData("Line-Length", false)]
    [InlineData("line_length", false)]
    [InlineData("no-such-rule", false)]
    [InlineData("", false)]
    public void RuleCatalog_IsKnown_Names_RecognizesOnlyYamllintRules(string name, bool expected)
    {
        // Arrange: the name is supplied by the data

        // Act: ask the catalog
        var known = RuleCatalog.IsKnown(name);

        // Assert: only the exact yamllint names are known
        Assert.Equal(expected, known);
    }

    /// <summary>
    ///     Validates that a null name is neither known nor implemented.
    /// </summary>
    [Fact]
    public void RuleCatalog_IsKnown_NullName_ReturnsFalse()
    {
        // Arrange: no name

        // Act / Assert: null is neither known nor implemented
        Assert.False(RuleCatalog.IsKnown(null!));
        Assert.False(RuleCatalog.IsImplemented(null!));
    }

    /// <summary>
    ///     Validates that a name that is not a rule is not implemented.
    /// </summary>
    [Fact]
    public void RuleCatalog_IsImplemented_UnknownName_ReturnsFalse()
    {
        // Arrange: a name that is not a rule

        // Act: ask the catalog
        var implemented = RuleCatalog.IsImplemented("no-such-rule");

        // Assert: not implemented
        Assert.False(implemented);
    }

    /// <summary>
    ///     Validates that valid options create a rule with the requested identifier.
    /// </summary>
    [Fact]
    public void RuleCatalog_Create_ValidOptions_ReturnsRuleWithId()
    {
        // Arrange: a catalog that implements one rule, and a valid option
        RuleDescriptor[] descriptors = [MarkerDescriptor("line-length")];
        var options = new Dictionary<string, OptionValue> { ["max"] = OptionValue.Integer(100) };

        // Act: create the rule
        var creation = RuleCatalog.Create(descriptors, "line-length", options);

        // Assert: the rule exists with the identifier and no problem is reported
        Assert.NotNull(creation.Rule);
        Assert.Equal("line-length", creation.Rule.Id);
        Assert.Empty(creation.Problems);
    }

    /// <summary>
    ///     Validates that invalid options are reported together and no rule is created.
    /// </summary>
    [Fact]
    public void RuleCatalog_Create_InvalidOption_ReportsProblem()
    {
        // Arrange: a catalog that implements one rule, with a bad value and an unknown option
        RuleDescriptor[] descriptors = [MarkerDescriptor("line-length")];
        var options = new Dictionary<string, OptionValue>
        {
            ["max"] = OptionValue.Text("wide"),
            ["bogus"] = OptionValue.Boolean(true)
        };

        // Act: create the rule
        var creation = RuleCatalog.Create(descriptors, "line-length", options);

        // Assert: no rule, and both problems are reported
        Assert.Null(creation.Rule);
        Assert.Equal(["bogus", "max"], creation.Problems.Select(p => p.OptionName));
    }

    /// <summary>
    ///     Validates that a known rule that is not implemented is accepted without validating its options.
    /// </summary>
    [Fact]
    public void RuleCatalog_Create_KnownButNotImplemented_AcceptsOptionsWithoutRule()
    {
        // Arrange: a catalog that implements nothing, and an arbitrary option
        var options = new Dictionary<string, OptionValue> { ["anything"] = OptionValue.Text("goes") };

        // Act: create a known rule that no descriptor implements
        var creation = RuleCatalog.Create([], "truthy", options);

        // Assert: neither a rule nor a problem
        Assert.Null(creation.Rule);
        Assert.Empty(creation.Problems);
    }

    /// <summary>
    ///     Validates that an unknown name is rejected as a programming error.
    /// </summary>
    [Fact]
    public void RuleCatalog_Create_UnknownName_ThrowsArgumentException()
    {
        // Arrange: no options
        var options = new Dictionary<string, OptionValue>();

        // Act / Assert: an unknown name throws and names the rule
        var exception = Assert.Throws<ArgumentException>(() => RuleCatalog.Create([], "no-such-rule", options));
        Assert.Contains("no-such-rule", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that null arguments are rejected.
    /// </summary>
    [Fact]
    public void RuleCatalog_Create_NullArguments_ThrowsArgumentNullException()
    {
        // Arrange: valid options to pair with null of the other arguments
        var options = new Dictionary<string, OptionValue>();

        // Act / Assert: null descriptors, name, and options are rejected
        Assert.Throws<ArgumentNullException>(() => RuleCatalog.Create(null!, "truthy", options));
        Assert.Throws<ArgumentNullException>(() => RuleCatalog.Create([], null!, options));
        Assert.Throws<ArgumentNullException>(() => RuleCatalog.Create([], "truthy", null!));
    }

    /// <summary>
    ///     Validates that creation succeeds with the built rule when the reader found no problem.
    /// </summary>
    [Fact]
    public void RuleCreation_FromReader_NoProblems_BuildsRule()
    {
        // Arrange: a reader without problems
        var reader = new OptionReader(new Dictionary<string, OptionValue>(), "max");

        // Act: complete creation
        var creation = RuleCreation.FromReader(reader, () => new MarkerRule("marker"));

        // Assert: the rule was built and no problems are reported
        Assert.NotNull(creation.Rule);
        Assert.Equal("marker", creation.Rule.Id);
        Assert.Empty(creation.Problems);
    }

    /// <summary>
    ///     Validates that creation fails with every problem and does not build the rule when the reader
    ///     found a problem.
    /// </summary>
    [Fact]
    public void RuleCreation_FromReader_Problems_FailsWithoutBuildingRule()
    {
        // Arrange: a reader with an unknown option and a bad value
        var reader = new OptionReader(
            new Dictionary<string, OptionValue>
            {
                ["max"] = OptionValue.Text("x"),
                ["other"] = OptionValue.Integer(1)
            },
            "max");
        _ = reader.ReadInteger("max", 80);
        var built = false;

        // Act: complete creation
        var creation = RuleCreation.FromReader(
            reader,
            () =>
            {
                built = true;
                return new MarkerRule("marker");
            });

        // Assert: both problems are reported, no rule exists, and the factory was not called
        Assert.Null(creation.Rule);
        Assert.Equal(["other", "max"], creation.Problems.Select(p => p.OptionName));
        Assert.False(built);
    }

    /// <summary>
    ///     Validates that a failed creation must carry at least one problem and a success must carry a rule.
    /// </summary>
    [Fact]
    public void RuleCreation_Factories_InvalidArguments_Throw()
    {
        // Arrange: no problems, no rule, no reader, and no factory
        var reader = new OptionReader(new Dictionary<string, OptionValue>());

        // Act / Assert: each invalid argument is rejected
        Assert.Throws<ArgumentException>(() => RuleCreation.Failure([]));
        Assert.Throws<ArgumentNullException>(() => RuleCreation.Failure(null!));
        Assert.Throws<ArgumentNullException>(() => RuleCreation.Success(null!));
        Assert.Throws<ArgumentNullException>(() => RuleCreation.FromReader(null!, () => new MarkerRule("marker")));
        Assert.Throws<ArgumentNullException>(() => RuleCreation.FromReader(reader, null!));
    }

    /// <summary>
    ///     The fixability that each implemented rule documents, by identifier.
    /// </summary>
    private static readonly Dictionary<string, RuleFixability> ExpectedFixability = new(StringComparer.Ordinal)
    {
        ["anchors"] = RuleFixability.Partial,
        ["braces"] = RuleFixability.Partial,
        ["brackets"] = RuleFixability.Partial,
        ["colons"] = RuleFixability.Full,
        ["commas"] = RuleFixability.Full,
        ["comments"] = RuleFixability.Full,
        ["comments-indentation"] = RuleFixability.Full,
        ["document-end"] = RuleFixability.Partial,
        ["document-start"] = RuleFixability.Partial,
        ["empty-lines"] = RuleFixability.Partial,
        ["empty-values"] = RuleFixability.Partial,
        ["float-values"] = RuleFixability.Partial,
        ["hyphens"] = RuleFixability.Full,
        ["indentation"] = RuleFixability.Partial,
        ["key-duplicates"] = RuleFixability.None,
        ["key-ordering"] = RuleFixability.Partial,
        ["line-length"] = RuleFixability.Partial,
        ["new-line-at-end-of-file"] = RuleFixability.Partial,
        ["new-lines"] = RuleFixability.Full,
        ["octal-values"] = RuleFixability.Partial,
        ["quoted-strings"] = RuleFixability.Partial,
        ["trailing-spaces"] = RuleFixability.Partial,
        ["truthy"] = RuleFixability.Full,
    };

    /// <summary>
    ///     Provides the expected fixability of every implemented rule as test data.
    /// </summary>
    /// <returns>One row per rule, with the identifier and the fixability.</returns>
    public static TheoryData<string, RuleFixability> ExpectedFixabilityRows()
    {
        var rows = new TheoryData<string, RuleFixability>();
        foreach (var (id, fixability) in ExpectedFixability)
        {
            rows.Add(id, fixability);
        }

        return rows;
    }

    /// <summary>
    ///     Validates the exact fixability of every implemented rule, by identifier.
    /// </summary>
    /// <param name="ruleId">The identifier of the rule.</param>
    /// <param name="expected">The fixability that the rule documents.</param>
    [Theory]
    [MemberData(nameof(ExpectedFixabilityRows))]
    public void RuleCatalog_GetFixability_ImplementedRule_ReturnsItsFixability(string ruleId, RuleFixability expected)
    {
        // Arrange: the identifier of an implemented rule

        // Act: ask the catalog
        var fixability = RuleCatalog.GetFixability(ruleId);

        // Assert: the fixability the rule documents
        Assert.Equal(expected, fixability);
    }

    /// <summary>
    ///     Validates that the expected fixabilities cover exactly the implemented rules, so that a new rule cannot
    ///     go without an expectation.
    /// </summary>
    [Fact]
    public void RuleCatalog_GetFixability_ExpectedRows_CoverTheImplementedRules()
    {
        // Arrange: the identifiers of the implemented rules
        var implemented = RuleCatalog.RuleIds.Where(RuleCatalog.IsImplemented).Order(StringComparer.Ordinal).ToList();

        // Act: take the identifiers that the expectations name
        var expected = ExpectedFixability.Keys.Order(StringComparer.Ordinal).ToList();

        // Assert: the same 23 rules
        Assert.Equal(implemented, expected);
        Assert.Equal(23, expected.Count);
    }

    /// <summary>
    ///     Validates that a rule that is unknown, not an exact identifier, or null is not fixable.
    /// </summary>
    [Theory]
    [InlineData("no-such-rule")]
    [InlineData("")]
    [InlineData("Trailing-Spaces")]
    [InlineData(" colons")]
    [InlineData(null)]
    public void RuleCatalog_GetFixability_UnknownOrNull_ReturnsNone(string? ruleId)
    {
        // Arrange: an identifier that no rule has, or null

        // Act: ask the catalog
        var fixability = RuleCatalog.GetFixability(ruleId!);

        // Assert: not fixable
        Assert.Equal(RuleFixability.None, fixability);
    }

    /// <summary>
    ///     Validates that a rule that the catalog knows but that is not implemented is not fixable.
    /// </summary>
    [Fact]
    public void RuleCatalog_GetFixability_KnownButNotImplementedRule_ReturnsNone()
    {
        // Arrange: the rules that are known and not implemented
        var notImplemented = RuleCatalog.RuleIds.Where(id => !RuleCatalog.IsImplemented(id)).ToList();

        // Act: ask the catalog for each of them
        var fixabilities = notImplemented.Select(RuleCatalog.GetFixability).ToList();

        // Assert: none of them is fixable
        Assert.All(fixabilities, fixability => Assert.Equal(RuleFixability.None, fixability));
    }

    /// <summary>
    ///     Validates that a rule is a fixable rule exactly when its descriptor states a fixability, for all
    ///     implemented rules, and that the catalog reports what the descriptor states.
    /// </summary>
    [Fact]
    public void RuleCatalog_Descriptors_FixabilityMatchesTheFixableContractOfTheRule()
    {
        // Arrange: every implemented descriptor, created with default options
        var descriptors = RuleCatalog.Descriptors;

        // Act: create each rule and compare
        var rows = descriptors
            .Select(d => (d.Id, d.Fixability, IsFixable: d.Create(new Dictionary<string, OptionValue>()).Rule is IFixableRule, Catalog: RuleCatalog.GetFixability(d.Id)))
            .ToList();

        // Assert: fixable rules have a fixability other than none, the others none, and the catalog agrees
        Assert.NotEmpty(rows);
        Assert.All(rows, row =>
        {
            Assert.Equal(row.Fixability != RuleFixability.None, row.IsFixable);
            Assert.Equal(row.Fixability, row.Catalog);
        });
    }

    /// <summary>
    ///     Validates the exact counts of the fixabilities of the 23 rules: 7 fixable fully, 15 partially, and 1
    ///     (<c>key-duplicates</c>) report-only.
    /// </summary>
    [Fact]
    public void RuleCatalog_GetFixability_ExactCounts_SevenFullFifteenPartialOneNone()
    {
        // Arrange: the fixability of every implemented rule
        var counts = RuleCatalog.ImplementedRuleIds.GroupBy(RuleCatalog.GetFixability).ToDictionary(g => g.Key, g => g.Count());

        // Act and assert: the counts that the documentation states
        Assert.Multiple(
            () => Assert.Equal(7, counts[RuleFixability.Full]),
            () => Assert.Equal(15, counts[RuleFixability.Partial]),
            () => Assert.Equal(1, counts[RuleFixability.None]),
            () => Assert.Equal(["key-duplicates"], RuleCatalog.ImplementedRuleIds.Where(id => RuleCatalog.GetFixability(id) == RuleFixability.None)));
    }

    /// <summary>
    ///     Validates which rules have unsafe fixes: the four that rewrite how a value is written or the order of keys.
    /// </summary>
    [Fact]
    public void RuleCatalog_GetFixSafety_UnsafeRules_AreTheValueAndOrderRules()
    {
        // Arrange: the rules whose fix safety is unsafe
        var unsafeRules = RuleCatalog.ImplementedRuleIds.Where(id => RuleCatalog.GetFixSafety(id) == FixSafety.Unsafe).ToList();

        // Act and assert: exactly the four rules, each of them fixable, and none for unknown names
        Assert.Multiple(
            () => Assert.Equal(["float-values", "key-ordering", "octal-values", "truthy"], unsafeRules),
            () => Assert.All(unsafeRules, id => Assert.NotEqual(RuleFixability.None, RuleCatalog.GetFixability(id))),
            () => Assert.Equal(FixSafety.Safe, RuleCatalog.GetFixSafety("key-duplicates")),
            () => Assert.Equal(FixSafety.Safe, RuleCatalog.GetFixSafety("no-such-rule")),
            () => Assert.Equal(FixSafety.Safe, RuleCatalog.GetFixSafety(null!)));
    }

    /// <summary>
    ///     Validates that the safety of a descriptor is the safety of its rule, and that a safe rule declares no
    ///     data relaxation, so that its fixes must keep the data under YAML 1.1 and YAML 1.2.
    /// </summary>
    [Fact]
    public void RuleCatalog_Descriptors_SafetyMatchesTheRuleAndSafeRulesHaveNoRelaxation()
    {
        // Arrange: every fixable rule, created with default options
        var rules = RuleCatalog.Descriptors
            .Select(d => (d.Id, d.Safety, Rule: d.Create(new Dictionary<string, OptionValue>()).Rule as IFixableRule))
            .Where(row => row.Rule is not null)
            .ToList();

        // Act and assert: the descriptor and the rule agree; safe rules have no relaxation; unsafe rules declare one
        Assert.NotEmpty(rules);
        Assert.All(rules, row =>
        {
            Assert.Equal(row.Safety, row.Rule!.Safety);
            Assert.Equal(row.Safety == FixSafety.Safe, row.Rule.Relaxation == DataRelaxation.None);
        });
    }
}
