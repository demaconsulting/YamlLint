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
///     Unit tests for <see cref="RuleFix"/>.
/// </summary>
public class RuleFixTests
{
    /// <summary>
    ///     The finding used by the tests.
    /// </summary>
    private static readonly RuleFinding Finding = new(3, 4, "message");

    /// <summary>
    ///     Validates that a fix that has edits is fixable.
    /// </summary>
    [Fact]
    public void RuleFix_IsFixable_WithEdits_IsTrue()
    {
        // Arrange: a fix with one edit
        var fix = new RuleFix(Finding, [TextEdit.Insert(0, "x")]);

        // Act and assert: it is fixable
        Assert.True(fix.IsFixable);
    }

    /// <summary>
    ///     Validates that a fix that has no edits is not fixable.
    /// </summary>
    [Fact]
    public void RuleFix_IsFixable_WithoutEdits_IsFalse()
    {
        // Arrange: a fix with an empty list of edits
        var fix = new RuleFix(Finding, []);

        // Act and assert: it is not fixable
        Assert.False(fix.IsFixable);
    }

    /// <summary>
    ///     Validates that the factory for a finding that cannot be fixed keeps the finding and has no edits.
    /// </summary>
    [Fact]
    public void RuleFix_Unfixable_Finding_KeepsFindingWithoutEdits()
    {
        // Arrange: a finding

        // Act: create the unfixable fix
        var fix = RuleFix.Unfixable(Finding);

        // Assert: the finding is kept, there are no edits, and the fix is not fixable
        Assert.Equal(Finding, fix.Finding);
        Assert.Empty(fix.Edits);
        Assert.False(fix.IsFixable);
    }

    /// <summary>
    ///     Validates that the factory with edits keeps the finding and the edits in their order.
    /// </summary>
    [Fact]
    public void RuleFix_Of_Edits_KeepsFindingAndEditsInOrder()
    {
        // Arrange: a finding and two edits in an order that is not the order of the offsets
        var first = TextEdit.Insert(8, "a");
        var second = TextEdit.Delete(1, 2);

        // Act: create the fix
        var fix = RuleFix.Of(Finding, first, second);

        // Assert: the finding and the edits are kept in the order given; the fix is fixable
        Assert.Equal(Finding, fix.Finding);
        Assert.Equal([first, second], fix.Edits);
        Assert.True(fix.IsFixable);
    }

    /// <summary>
    ///     Validates that the factory without edits creates a fix that is not fixable.
    /// </summary>
    [Fact]
    public void RuleFix_Of_NoEdits_IsNotFixable()
    {
        // Arrange: a finding and no edits

        // Act: create the fix
        var fix = RuleFix.Of(Finding);

        // Assert: the fix has no edits and is not fixable
        Assert.Empty(fix.Edits);
        Assert.False(fix.IsFixable);
    }
}
