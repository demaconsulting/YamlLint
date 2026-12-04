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
///     Unit tests for <see cref="RuleFix"/> and for the enumerations of the fixable rule contract.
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
    ///     Validates that a later change of the collection that a fix was created with does not change the fix.
    /// </summary>
    [Fact]
    public void RuleFix_Constructor_Edits_AreSnapshotOfTheCollectionPassed()
    {
        // Arrange: a mutable list of edits that a fix is created from
        var edit = TextEdit.Insert(1, "a");
        var edits = new List<TextEdit> { edit };
        var fix = new RuleFix(Finding, edits);

        // Act: change the list after the fix was created
        edits.Add(TextEdit.Insert(5, "b"));
        edits[0] = TextEdit.Delete(0, 1);

        // Assert: the fix still has the original edits, and its collection cannot be changed
        Assert.Multiple(
            () => Assert.Equal([edit], fix.Edits),
            () => Assert.False(fix.Edits is List<TextEdit>),
            () => Assert.Throws<NotSupportedException>(() => ((IList<TextEdit>)fix.Edits).Add(edit)));
    }

    /// <summary>
    ///     Validates that the factory takes a snapshot of the array that it is given.
    /// </summary>
    [Fact]
    public void RuleFix_Of_Array_AreSnapshotOfTheArrayPassed()
    {
        // Arrange: an array of edits
        var edit = TextEdit.Insert(1, "a");
        var edits = new[] { edit };
        var fix = RuleFix.Of(Finding, edits);

        // Act: change the array after the fix was created
        edits[0] = TextEdit.Insert(9, "z");

        // Assert: the fix keeps the original edit
        Assert.Equal([edit], fix.Edits);
    }

    /// <summary>
    ///     Validates that creating a fix without a collection of edits is rejected.
    /// </summary>
    [Fact]
    public void RuleFix_Constructor_NullEdits_ThrowsArgumentNullException()
    {
        // Arrange: no collection of edits

        // Act and assert: the fix cannot be created
        Assert.Throws<ArgumentNullException>(() => new RuleFix(Finding, null!));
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

    /// <summary>
    ///     Validates that the phases are ordered content, layout, wrapping, which is the order in which the engine applies them.
    /// </summary>
    [Fact]
    public void FixPhase_Order_ContentBeforeLayoutBeforeWrapping()
    {
        // Arrange: the phases in the order of their declaration
        var phases = new[] { FixPhase.Wrapping, FixPhase.Content, FixPhase.Layout };

        // Act: sort them
        var sorted = phases.Order().ToList();

        // Assert: content comes first and wrapping last
        Assert.Equal([FixPhase.Content, FixPhase.Layout, FixPhase.Wrapping], sorted);
    }

    /// <summary>
    ///     Validates that the data relaxations are distinct flags that combine, and that none means no relaxation.
    /// </summary>
    [Fact]
    public void DataRelaxation_Flags_AreDistinctAndCombine()
    {
        // Arrange: both relaxations combined
        var both = DataRelaxation.KeyOrder | DataRelaxation.Yaml12Values;

        // Act and assert: each flag is in the combination, none is in neither, and the two differ
        Assert.Multiple(
            () => Assert.NotEqual(DataRelaxation.KeyOrder, DataRelaxation.Yaml12Values),
            () => Assert.True(both.HasFlag(DataRelaxation.KeyOrder)),
            () => Assert.True(both.HasFlag(DataRelaxation.Yaml12Values)),
            () => Assert.Equal(DataRelaxation.None, default),
            () => Assert.False(DataRelaxation.None.HasFlag(DataRelaxation.KeyOrder)));
    }

    /// <summary>
    ///     Validates that a rule without a fix is the default fixability and that the fixabilities grow with their coverage.
    /// </summary>
    [Fact]
    public void RuleFixability_Values_DefaultIsNoneAndCoverageGrows()
    {
        // Arrange: the three values

        // Act and assert: none is the default, and partial lies between none and full
        Assert.Multiple(
            () => Assert.Equal(RuleFixability.None, default),
            () => Assert.True(RuleFixability.None < RuleFixability.Partial),
            () => Assert.True(RuleFixability.Partial < RuleFixability.Full));
    }

    /// <summary>
    ///     Validates that the factory for a finding that cannot be fixed with a reason keeps the reason and has no edits.
    /// </summary>
    [Fact]
    public void RuleFix_Unfixable_WithReason_KeepsReasonAndHasNoEdits()
    {
        // Arrange: a finding and a reason

        // Act: create the unfixable fix with the reason
        var fix = RuleFix.Unfixable(Finding, "why it stays");

        // Assert: the finding and the reason are kept, there are no edits, and a null reason is rejected
        Assert.Equal(Finding, fix.Finding);
        Assert.Equal("why it stays", fix.Reason);
        Assert.False(fix.IsFixable);
        Assert.Equal("reason", Assert.Throws<ArgumentNullException>(() => RuleFix.Unfixable(Finding, null!)).ParamName);
    }

    /// <summary>
    ///     Validates that a fix is safe and has no reason by default, and that a single fix can be marked as unsafe.
    /// </summary>
    [Fact]
    public void RuleFix_Safety_DefaultsToSafeAndCanBeSetPerFix()
    {
        // Arrange: a fix with an edit
        var fix = RuleFix.Of(Finding, TextEdit.Insert(0, "x"));

        // Act: mark a copy of it as unsafe
        var unsafeFix = fix with { Safety = FixSafety.Unsafe };

        // Assert: the default is safe without a reason; the copy is unsafe and keeps its edits
        Assert.Equal(FixSafety.Safe, fix.Safety);
        Assert.Null(fix.Reason);
        Assert.Null(RuleFix.Unfixable(Finding).Reason);
        Assert.Equal(FixSafety.Unsafe, unsafeFix.Safety);
        Assert.Equal(fix.Edits, unsafeFix.Edits);
    }

    /// <summary>
    ///     Validates that a fix has no fallback by default, that the fallback it is given is a snapshot that a later
    ///     change of the collection does not change, and that a missing collection is rejected.
    /// </summary>
    [Fact]
    public void RuleFix_Fallback_IsASnapshotAndEmptyByDefault()
    {
        // Arrange: a mutable list of fallback edits
        var edit = TextEdit.Insert(1, "a");
        var edits = new List<TextEdit> { edit };
        var fix = RuleFix.Of(Finding, TextEdit.Insert(0, "x")) with { Fallback = edits };

        // Act: change the list after the fix was created
        edits.Add(TextEdit.Insert(5, "b"));
        edits[0] = TextEdit.Delete(0, 1);

        // Assert: no fallback by default, the original fallback edits are kept, and null is rejected
        Assert.Multiple(
            () => Assert.Empty(RuleFix.Of(Finding, TextEdit.Insert(0, "x")).Fallback),
            () => Assert.Empty(default(RuleFix).Fallback),
            () => Assert.Equal([edit], fix.Fallback),
            () => Assert.False(fix.Fallback is List<TextEdit>),
            () => Assert.Throws<ArgumentNullException>(() => RuleFix.Of(Finding) with { Fallback = null! }));
    }
}
