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

namespace DemaConsulting.YamlLint.Tests.Fixing;

/// <summary>
///     Unit tests for <see cref="AppliedFix"/> and <see cref="RefusedFix"/>.
/// </summary>
public class AppliedFixTests
{
    /// <summary>
    ///     Validates that an applied fix keeps what it was given.
    /// </summary>
    [Fact]
    public void AppliedFix_Constructor_StoresEveryValue()
    {
        // Arrange: no preparation is needed
        // Act: create the record
        var fix = new AppliedFix("trailing-spaces", 3, 7, "trailing spaces", 2);

        // Assert: every property has its value
        Assert.Multiple(
            () => Assert.Equal("trailing-spaces", fix.RuleId),
            () => Assert.Equal(3, fix.Line),
            () => Assert.Equal(7, fix.Column),
            () => Assert.Equal("trailing spaces", fix.Message),
            () => Assert.Equal(2, fix.Pass));
    }

    /// <summary>
    ///     Validates that applied fixes are equal by value and a with expression changes a copy.
    /// </summary>
    [Fact]
    public void AppliedFix_Equality_IsByValueAndWithChangesCopy()
    {
        // Arrange: two equal records and one that differs in the pass
        var first = new AppliedFix("colons", 1, 2, "too many spaces after colon", 1);
        var second = new AppliedFix("colons", 1, 2, "too many spaces after colon", 1);

        // Act: create a copy that differs
        var later = first with { Pass = 2 };

        // Assert: equal by value, the copy differs, and the original is unchanged
        Assert.Multiple(
            () => Assert.Equal(first, second),
            () => Assert.Equal(first.GetHashCode(), second.GetHashCode()),
            () => Assert.NotEqual(first, later),
            () => Assert.Equal(1, first.Pass),
            () => Assert.Equal(2, later.Pass));
    }

    /// <summary>
    ///     Validates that an applied fix is not equal to one that differs in any property.
    /// </summary>
    [Fact]
    public void AppliedFix_Equality_AnyDifferentProperty_IsNotEqual()
    {
        // Arrange: a record and copies that each differ in one property
        var fix = new AppliedFix("colons", 1, 2, "message", 1);

        // Act and assert: each difference is noticed
        Assert.Multiple(
            () => Assert.NotEqual(fix, fix with { RuleId = "commas" }),
            () => Assert.NotEqual(fix, fix with { Line = 2 }),
            () => Assert.NotEqual(fix, fix with { Column = 3 }),
            () => Assert.NotEqual(fix, fix with { Message = "other" }),
            () => Assert.NotEqual(fix, fix with { Pass = 2 }));
    }

    /// <summary>
    ///     Validates that a refused fix keeps what it was given.
    /// </summary>
    [Fact]
    public void RefusedFix_Constructor_StoresEveryValue()
    {
        // Arrange: no preparation is needed
        // Act: create the record
        var fix = new RefusedFix("document-start", 4, 1, "found forbidden document start", "the fix would change the data that the file loads to");

        // Assert: every property has its value
        Assert.Multiple(
            () => Assert.Equal("document-start", fix.RuleId),
            () => Assert.Equal(4, fix.Line),
            () => Assert.Equal(1, fix.Column),
            () => Assert.Equal("found forbidden document start", fix.Message),
            () => Assert.Equal("the fix would change the data that the file loads to", fix.Reason));
    }

    /// <summary>
    ///     Validates that refused fixes are equal by value and a with expression changes a copy.
    /// </summary>
    [Fact]
    public void RefusedFix_Equality_IsByValueAndWithChangesCopy()
    {
        // Arrange: two equal records
        var first = new RefusedFix("empty-lines", 5, 1, "too many blank lines", "reason");
        var second = new RefusedFix("empty-lines", 5, 1, "too many blank lines", "reason");

        // Act: create copies that each differ in one property
        var otherReason = first with { Reason = "other" };
        var otherLine = first with { Line = 6 };

        // Assert: equal by value, and the copies differ
        Assert.Multiple(
            () => Assert.Equal(first, second),
            () => Assert.Equal(first.GetHashCode(), second.GetHashCode()),
            () => Assert.NotEqual(first, otherReason),
            () => Assert.NotEqual(first, otherLine),
            () => Assert.NotEqual(first, first with { RuleId = "x" }),
            () => Assert.NotEqual(first, first with { Column = 2 }),
            () => Assert.NotEqual(first, first with { Message = "x" }));
    }

    /// <summary>
    ///     Validates that an applied fix and a refused fix of the same position are different kinds of record.
    /// </summary>
    [Fact]
    public void AppliedFix_NotEqualToRefusedFix()
    {
        // Arrange: records that describe the same problem
        object applied = new AppliedFix("colons", 1, 2, "message", 1);
        object refused = new RefusedFix("colons", 1, 2, "message", "1");

        // Act and assert: they are never equal
        Assert.NotEqual(applied, refused);
    }
}
