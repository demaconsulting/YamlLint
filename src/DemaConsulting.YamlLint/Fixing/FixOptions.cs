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

namespace DemaConsulting.YamlLint.Fixing;

/// <summary>
///     The options of a fixing run.
/// </summary>
/// <remarks>
///     The options are separate from the lint settings, which select and configure the rules: they say how hard
///     the engine tries. The record is immutable and safe for concurrent use.
/// </remarks>
public sealed record FixOptions
{
    /// <summary>
    ///     The number of passes that a run makes at most when the caller does not say otherwise.
    /// </summary>
    public const int DefaultMaxPasses = 10;

    /// <summary>
    ///     The largest number of passes that can be asked for.
    /// </summary>
    public const int LargestMaxPasses = 1000;

    /// <summary>
    ///     The number of passes that a run makes at most.
    /// </summary>
    private readonly int _maxPasses = DefaultMaxPasses;

    /// <summary>
    ///     Gets the options with every value at its default.
    /// </summary>
    public static FixOptions Default { get; } = new();

    /// <summary>
    ///     Gets a value that tells whether the fixes of the unsafe rules are applied. The default is
    ///     <see langword="false"/>: only fixes that change formatting and keep the loaded data identical under
    ///     YAML 1.1 and YAML 1.2 are applied.
    /// </summary>
    /// <remarks>
    ///     The unsafe fixes rewrite how a value is written (<c>truthy</c>, <c>octal-values</c>, <c>float-values</c>:
    ///     the YAML 1.1 value is kept, the YAML 1.2 value may differ) or put the keys of a mapping in order
    ///     (<c>key-ordering</c>), and turn a quoted value with line breaks into a folded block when its line is too long
    ///     (<c>line-length</c>, with the data identical). Each is still guarded: it may change only what its rule
    ///     declares. The rule
    ///     <c>key-duplicates</c> has no fix, safe or unsafe.
    /// </remarks>
    public bool UnsafeFixes { get; init; }

    /// <summary>
    ///     Gets the number of passes that a run makes at most; the default is <see cref="DefaultMaxPasses"/>.
    /// </summary>
    /// <remarks>
    ///     A pass checks the text, applies the fixes that do not overlap, and checks that the loaded data is
    ///     unchanged. A run stops earlier when no fixable problem is left or a pass makes no progress. Fixes
    ///     that depend on each other, such as the rewrap of a long line after its spaces were fixed, need
    ///     further passes; the default is far more than ordinary files need.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is below 1 or above <see cref="LargestMaxPasses"/>.</exception>
    public int MaxPasses
    {
        get => _maxPasses;
        init
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, LargestMaxPasses);
            _maxPasses = value;
        }
    }
}
