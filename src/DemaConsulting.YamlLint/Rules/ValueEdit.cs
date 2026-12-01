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
///     A text edit that a fix applies to a document: the exact span of the text to replace and the canonical
///     text to put in its place.
/// </summary>
/// <remarks>
///     The span is half open and counts UTF-16 units, like <see cref="SourcePosition.Index"/>:
///     <see cref="StartIndex"/> is the offset of the first replaced character and <see cref="EndIndex"/> the
///     offset just after the last one. An edit with equal offsets inserts the replacement. The replacement is
///     chosen so that the edited document loads with the same data as the document before the edit under the
///     YAML 1.1 rules that yamllint uses, with the exceptions that each rule documents. Instances are
///     immutable and safe for concurrent use.
/// </remarks>
/// <param name="StartIndex">The 0-based offset of the first character to replace.</param>
/// <param name="EndIndex">The 0-based offset just after the last character to replace; not less than <paramref name="StartIndex"/>.</param>
/// <param name="Replacement">The text to put in place of the span; never <see langword="null"/>.</param>
internal readonly record struct ValueEdit(int StartIndex, int EndIndex, string Replacement);
