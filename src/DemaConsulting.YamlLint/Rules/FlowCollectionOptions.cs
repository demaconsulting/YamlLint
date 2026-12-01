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
///     The validated options of a rule for flow collections.
/// </summary>
/// <remarks>
///     The values are as the user wrote them: a value of -1 for an option for an empty collection is resolved by
///     <see cref="FlowCollectionRule"/>. The type is immutable and safe for concurrent use.
/// </remarks>
/// <param name="Forbid">Which collections are forbidden.</param>
/// <param name="MinInside">The fewest characters inside a collection that is not empty, or -1.</param>
/// <param name="MaxInside">The most characters inside a collection that is not empty, or -1.</param>
/// <param name="MinInsideEmpty">The fewest characters inside an empty collection, or -1 for <paramref name="MinInside"/>.</param>
/// <param name="MaxInsideEmpty">The most characters inside an empty collection, or -1 for <paramref name="MaxInside"/>.</param>
internal readonly record struct FlowCollectionOptions(
    ForbidMode Forbid,
    int MinInside,
    int MaxInside,
    int MinInsideEmpty,
    int MaxInsideEmpty);
