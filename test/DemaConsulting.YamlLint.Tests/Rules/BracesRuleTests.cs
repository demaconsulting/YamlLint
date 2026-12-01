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

namespace DemaConsulting.YamlLint.Tests.Rules;

/// <summary>
///     Unit tests for <see cref="BracesRule"/>: what is specific to the rule for braces. The behavior that the rules for
///     braces and brackets share is tested in <see cref="FlowCollectionRuleTests"/>, which this class runs for the rule.
/// </summary>
/// <remarks>
///     The expected findings are the output of yamllint 1.38 for the same texts. As in the shared tests, the texts are
///     written for flow mappings in braces and flow sequences in brackets, and the rule for brackets is given the same
///     texts with braces and brackets swapped.
/// </remarks>
public class BracesRuleTests : FlowCollectionRuleTests
{
    /// <inheritdoc/>
    internal override RuleDescriptor Descriptor => BracesRule.Descriptor;

    /// <inheritdoc/>
    internal override bool UsesBraces => true;

    /// <summary>
    ///     Validates that the rule has its identifier and is created without options.
    /// </summary>
    [Fact]
    public void BracesRule_Create_NoOptions_CreatesRuleWithId()
    {
        // Arrange: no options

        // Act: create the rule
        var creation = Create();

        // Assert: a rule with the identifier and no problems
        Assert.Empty(creation.Problems);
        Assert.Equal("braces", Assert.IsType<BracesRule>(creation.Rule).Id);
        Assert.Equal("braces", BracesRule.Descriptor.Id);
    }

    /// <summary>
    ///     Validates that each message of the rule has the words for braces.
    /// </summary>
    [Fact]
    public void BracesRule_Check_Messages_NameTheBraces()
    {
        // Arrange: a collection with spaces inside, an empty one with spaces, one without spaces where one is
        // required, an empty one without spaces where one is required, and a forbidden one
        var spaces = "a: { a }\nb: { }\n";
        var tight = "a: {a}\nb: {}\n";

        // Act: check with the defaults, with one space required, and with the collections forbidden
        var many = Check(spaces);
        var few = Check(tight, ("min-spaces-inside", OptionValue.Integer(1)), ("min-spaces-inside-empty", OptionValue.Integer(1)));
        var forbidden = Check(tight, ("forbid", OptionValue.Boolean(true)));

        // Assert: the messages of yamllint
        Assert.Equal(
            [
                "too many spaces inside braces",
                "too many spaces inside braces",
                "too many spaces inside empty braces"
            ],
            many.Select(f => f.Message));
        Assert.Equal(
            ["too few spaces inside braces", "too few spaces inside braces", "too few spaces inside empty braces"],
            few.Select(f => f.Message));
        Assert.Equal(["forbidden flow mapping", "forbidden flow mapping"], forbidden.Select(f => f.Message));
    }

    /// <summary>
    ///     Validates that the rule neither checks nor forbids flow sequences.
    /// </summary>
    [Fact]
    public void BracesRule_Check_OtherCollections_AreNotChecked()
    {
        // Arrange: flow sequences with spaces inside, in block and flow context
        var text = "a: [ b ]\nc: [ ]\nd: [ x, y ]\n";

        // Act: check with the defaults and with every collection forbidden
        var byDefault = Check(text);
        var forbidden = Check(text, ("forbid", OptionValue.Boolean(true)));

        // Assert: nothing is reported
        Assert.Empty(byDefault);
        Assert.Empty(forbidden);
    }
}
