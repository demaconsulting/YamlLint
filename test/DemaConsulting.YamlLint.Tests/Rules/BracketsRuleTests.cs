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

using DemaConsulting.YamlLint.Rules;
using DemaConsulting.YamlLint.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tests.Rules;

/// <summary>
///     Unit tests for <see cref="BracketsRule"/>: what is specific to the rule for brackets. The behavior that the rules for
///     braces and brackets share is tested in <see cref="FlowCollectionRuleTests"/>, which this class runs for the rule.
/// </summary>
/// <remarks>
///     The expected findings are the output of yamllint 1.38 for the same texts. As in the shared tests, the texts are
///     written for flow mappings in braces and flow sequences in brackets, and the rule for brackets is given the same
///     texts with braces and brackets swapped.
/// </remarks>
public class BracketsRuleTests : FlowCollectionRuleTests
{
    /// <inheritdoc/>
    internal override RuleDescriptor Descriptor => BracketsRule.Descriptor;

    /// <inheritdoc/>
    internal override bool UsesBraces => false;

    /// <summary>
    ///     Validates that the rule has its identifier and is created without options.
    /// </summary>
    [Fact]
    public void BracketsRule_Create_NoOptions_CreatesRuleWithId()
    {
        // Arrange: no options

        // Act: create the rule
        var creation = Create();

        // Assert: a rule with the identifier and no problems
        Assert.Empty(creation.Problems);
        Assert.Equal("brackets", Assert.IsType<BracketsRule>(creation.Rule).Id);
        Assert.Equal("brackets", BracketsRule.Descriptor.Id);
    }

    /// <summary>
    ///     Validates that a collection that is forbidden is reported with the words for a flow sequence.
    /// </summary>
    [Fact]
    public void BracketsRule_Check_ForbiddenMessage_NamesTheFlowSequence()
    {
        // Arrange: a collection with content and an empty one, written without spaces
        var tight = "a: {a}\nb: {}\n";

        // Act: check with the collections forbidden
        var forbidden = Check(tight, ("forbid", OptionValue.Boolean(true)));

        // Assert: the message of yamllint, once for each collection
        Assert.Equal(["forbidden flow sequence", "forbidden flow sequence"], forbidden.Select(f => f.Message));
    }

    /// <summary>
    ///     Validates that too many spaces inside a collection are reported with the words for brackets.
    /// </summary>
    [Fact]
    public void BracketsRule_Check_TooManyMessage_NamesTheBrackets()
    {
        // Arrange: a collection with a space inside on both sides
        var spaces = "a: { a }\n";

        // Act: check with the defaults
        var many = Check(spaces);

        // Assert: the message of yamllint, once for each side
        Assert.Equal(["too many spaces inside brackets", "too many spaces inside brackets"], many.Select(f => f.Message));
    }

    /// <summary>
    ///     Validates that too few spaces inside a collection are reported with the words for brackets.
    /// </summary>
    [Fact]
    public void BracketsRule_Check_TooFewMessage_NamesTheBrackets()
    {
        // Arrange: a collection without spaces inside
        var tight = "a: {a}\n";

        // Act: check with one space required inside
        var few = Check(tight, ("min-spaces-inside", OptionValue.Integer(1)));

        // Assert: the message of yamllint, once for each side
        Assert.Equal(["too few spaces inside brackets", "too few spaces inside brackets"], few.Select(f => f.Message));
    }

    /// <summary>
    ///     Validates that too many spaces inside an empty collection are reported with the words for empty brackets.
    /// </summary>
    [Fact]
    public void BracketsRule_Check_TooManyEmptyMessage_NamesTheEmptyBrackets()
    {
        // Arrange: an empty collection with a space inside
        var spaces = "b: { }\n";

        // Act: check with the defaults
        var many = Check(spaces);

        // Assert: the message of yamllint
        Assert.Equal(["too many spaces inside empty brackets"], many.Select(f => f.Message));
    }

    /// <summary>
    ///     Validates that too few spaces inside an empty collection are reported with the words for empty brackets.
    /// </summary>
    [Fact]
    public void BracketsRule_Check_TooFewEmptyMessage_NamesTheEmptyBrackets()
    {
        // Arrange: an empty collection without spaces inside
        var tight = "b: {}\n";

        // Act: check with one space required inside an empty collection
        var few = Check(tight, ("min-spaces-inside-empty", OptionValue.Integer(1)));

        // Assert: the message of yamllint
        Assert.Equal(["too few spaces inside empty brackets"], few.Select(f => f.Message));
    }
    /// <summary>
    ///     Validates that the rule neither checks nor forbids flow mappings.
    /// </summary>
    [Fact]
    public void BracketsRule_Check_OtherCollections_AreNotChecked()
    {
        // Arrange: flow mappings with spaces inside, in block and flow context
        var text = "a: [ b ]\nc: [ ]\nd: [ x, y ]\n";

        // Act: check with the defaults and with every collection forbidden
        var byDefault = Check(text);
        var forbidden = Check(text, ("forbid", OptionValue.Boolean(true)));

        // Assert: nothing is reported
        Assert.Empty(byDefault);
        Assert.Empty(forbidden);
    }

    /// <summary>
    ///     Validates that the rule is partially fixable: spaces are fixed, forbidden collections are not.
    /// </summary>
    [Fact]
    public void BracketsRule_Fix_Fixability_IsPartial()
    {
        // Arrange: the descriptor of the rule

        // Act and assert: partial, because forbidden collections cannot be rewritten
        Assert.Equal(RuleFixability.Partial, BracketsRule.Descriptor.Fixability);
        Assert.IsType<IFixableRule>(Create().Rule, exactMatch: false);
    }

    /// <summary>
    ///     Validates the fix of spaces inside brackets, and that braces are left alone.
    /// </summary>
    [Fact]
    public void BracketsRule_Fix_SpacesInsideBracketsOnly_OnlyBracketsAreChanged()
    {
        // Arrange: flow sequences and a flow mapping, all with spaces inside
        const string text = "a: [ x, y ]\nc: [ ]\nd: { b: 1 }\n";

        // Act: fix with only this rule enabled
        var fixedFile = FixSupport.FixOnly(text, "brackets");

        // Assert: the brackets are tight, the braces are as they were
        Assert.Equal("a: [x, y]\nc: []\nd: { b: 1 }\n", fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
    }

    /// <summary>
    ///     Validates that a forbidden flow sequence has no fix, while a flow mapping next to it is not a problem of
    ///     this rule.
    /// </summary>
    [Fact]
    public void BracketsRule_Fix_ForbiddenFlowSequence_IsReportedWithoutFix()
    {
        // Arrange: a flow sequence and a flow mapping
        const string text = "a: [x, y]\nd: {b: 1}\n";

        // Act: fix with all flow sequences forbidden
        var fixedFile = FixSupport.FixOnly(text, "brackets", RuleFixing.Bool("forbid", true));

        // Assert: nothing changes, one problem remains and it is not fixable
        Assert.Equal(text, fixedFile.FixedText);
        var problem = Assert.Single(fixedFile.RemainingProblems);
        Assert.Equal(1, problem.Line);
        Assert.False(problem.Fixable);
    }
}
