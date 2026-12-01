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
///     A position in the text of a document, as an offset into the text and as the line and column that
///     rules report.
/// </summary>
/// <remarks>
///     The offset is what a later fix needs to edit the text exactly; the line and column are what a finding
///     reports. The offset counts UTF-16 units, as every .NET string index does, and is 0-based. The line is
///     1-based and follows the line view of <see cref="SourceDocument"/>. The column is 1-based and counts
///     Unicode code points, as yamllint does. A position of the text end that follows a final line break is on
///     the line after the last line, in column 1. Values are immutable and safe for concurrent use.
/// </remarks>
/// <param name="Index">The 0-based UTF-16 offset into <see cref="SourceDocument.Text"/>.</param>
/// <param name="Line">The 1-based line number.</param>
/// <param name="Column">The 1-based column, counted in Unicode code points.</param>
internal readonly record struct SourcePosition(int Index, int Line, int Column);
