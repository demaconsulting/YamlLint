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
///     Unit tests for <see cref="FixOptions"/>.
/// </summary>
public class FixOptionsTests
{
    /// <summary>
    ///     Validates that a new instance allows ten passes.
    /// </summary>
    [Fact]
    public void FixOptions_MaxPasses_Default_IsTen()
    {
        // Arrange: no preparation is needed
        // Act: create options without values
        var options = new FixOptions();

        // Assert: ten passes are allowed, as the constant says
        Assert.Multiple(
            () => Assert.Equal(10, options.MaxPasses),
            () => Assert.Equal(FixOptions.DefaultMaxPasses, options.MaxPasses),
            () => Assert.Equal(10, FixOptions.DefaultMaxPasses));
    }

    /// <summary>
    ///     Validates that the shared default options carry the default values and are the same instance every time.
    /// </summary>
    [Fact]
    public void FixOptions_Default_HasDefaultValuesAndIsShared()
    {
        // Arrange: no preparation is needed
        // Act: read the default options twice
        var first = FixOptions.Default;
        var second = FixOptions.Default;

        // Assert: the default values, the same instance, and equal to a new instance
        Assert.Multiple(
            () => Assert.Equal(FixOptions.DefaultMaxPasses, first.MaxPasses),
            () => Assert.Same(first, second),
            () => Assert.Equal(new FixOptions(), first));
    }

    /// <summary>
    ///     Validates that the largest number of passes that can be asked for is 1000.
    /// </summary>
    [Fact]
    public void FixOptions_LargestMaxPasses_IsOneThousand()
    {
        // Arrange: no preparation is needed
        // Act and assert: the constant has the documented value
        Assert.Equal(1000, FixOptions.LargestMaxPasses);
    }

    /// <summary>
    ///     Validates that every number of passes from 1 to 1000 can be asked for, at and around the bounds.
    /// </summary>
    /// <param name="maxPasses">The number of passes.</param>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(10)]
    [InlineData(999)]
    [InlineData(1000)]
    public void FixOptions_MaxPasses_ValidValue_IsStored(int maxPasses)
    {
        // Arrange: no preparation is needed
        // Act: create options with the value
        var options = new FixOptions { MaxPasses = maxPasses };

        // Assert: the value is stored
        Assert.Equal(maxPasses, options.MaxPasses);
    }

    /// <summary>
    ///     Validates that a number of passes outside of 1 to 1000 is rejected.
    /// </summary>
    /// <param name="maxPasses">The number of passes.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1001)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    public void FixOptions_MaxPasses_InvalidValue_ThrowsArgumentOutOfRangeException(int maxPasses)
    {
        // Arrange: no preparation is needed
        // Act and assert: the value is rejected when it is assigned
        Assert.Throws<ArgumentOutOfRangeException>(() => new FixOptions { MaxPasses = maxPasses });
    }

    /// <summary>
    ///     Validates that a with expression changes the number of passes and keeps the original, and that it validates the new value.
    /// </summary>
    [Fact]
    public void FixOptions_With_ChangesCopyAndValidates()
    {
        // Arrange: the default options
        var original = FixOptions.Default;

        // Act: create a changed copy
        var changed = original with { MaxPasses = 3 };

        // Assert: the copy is changed, the original is not, and an invalid value is rejected
        Assert.Multiple(
            () => Assert.Equal(3, changed.MaxPasses),
            () => Assert.Equal(10, original.MaxPasses),
            () => Assert.Throws<ArgumentOutOfRangeException>(() => original with { MaxPasses = 0 }));
    }

    /// <summary>
    ///     Validates that options with the same number of passes are equal and others are not.
    /// </summary>
    [Fact]
    public void FixOptions_Equality_IsByValue()
    {
        // Arrange: options with 5 passes twice and with 6 passes
        var first = new FixOptions { MaxPasses = 5 };
        var second = new FixOptions { MaxPasses = 5 };
        var other = new FixOptions { MaxPasses = 6 };

        // Act and assert: equal by value, with equal hash codes
        Assert.Multiple(
            () => Assert.Equal(first, second),
            () => Assert.Equal(first.GetHashCode(), second.GetHashCode()),
            () => Assert.NotEqual(first, other));
    }
}
