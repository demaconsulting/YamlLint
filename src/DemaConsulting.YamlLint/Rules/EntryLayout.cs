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
///     The text that one entry of a mapping occupies, as character offsets into the document.
/// </summary>
/// <remarks>
///     For an entry of a block mapping the offsets divide the text of the entry's position into the lines that
///     stay in place (from <see cref="SliceStart"/> to <see cref="LeadStart"/>), the leading comments (to
///     <see cref="LineStart"/>), the text before the key on its line (to <see cref="KeyStart"/>), the key and the
///     value up to <see cref="BodyEnd"/>, and the line terminator. For an entry of a flow mapping only
///     <see cref="KeyStart"/> and <see cref="BodyEnd"/> are meaningful: the span of the entry. Instances are
///     immutable and safe for concurrent use.
/// </remarks>
/// <param name="SliceStart">The offset where the position of the entry starts: just after the terminator of the entry before it.</param>
/// <param name="LeadStart">The offset of the first line of the leading comments, or of <paramref name="LineStart"/> when there are none.</param>
/// <param name="LineStart">The offset of the start of the line that has the key.</param>
/// <param name="KeyStart">The offset of the first character of the key.</param>
/// <param name="BodyEnd">The offset after the last character of the last line of the entry, before its terminator.</param>
/// <param name="Terminator">The line terminator after the last line of the entry; empty at the end of the text.</param>
internal sealed record EntryLayout(int SliceStart, int LeadStart, int LineStart, int KeyStart, int BodyEnd, string Terminator)
{
    /// <summary>
    ///     Gets the offset after the terminator of the entry, where the position of the next entry starts.
    /// </summary>
    public int SliceEnd => BodyEnd + Terminator.Length;
}
