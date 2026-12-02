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

namespace DemaConsulting.YamlLint.Rules;

/// <summary>
///     How far the lines of a document move to get the indentation that the <c>indentation</c> rule expects.
/// </summary>
/// <remarks>
///     The shifts are what the walk of the fix recorded: the number of characters that each line with content
///     moves by, the line whose finding causes the move, the block scalars, and the lines that start with
///     content. The value is immutable and safe for concurrent use.
/// </remarks>
/// <param name="Deltas">The number of characters (negative to the left) that a line moves by.</param>
/// <param name="Owners">For each line in <paramref name="Deltas"/>, the line whose finding causes the move.</param>
/// <param name="Blocks">The block scalars.</param>
/// <param name="ContentLines">The lines that start with content, in line order, with the indentation they have.</param>
internal sealed record IndentationShifts(
    IReadOnlyDictionary<int, int> Deltas,
    IReadOnlyDictionary<int, int> Owners,
    IReadOnlyList<BlockScalarLines> Blocks,
    IReadOnlyList<IndentationRule.IndentedLine> ContentLines);
