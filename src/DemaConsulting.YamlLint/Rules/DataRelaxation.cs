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
///     The differences in the loaded data that a fix is allowed to cause, because they do not change what a
///     loader returns.
/// </summary>
/// <remarks>
///     The parse-equivalence check that guards every pass compares the data before and after exactly. A rule
///     whose fix is a deliberate rewrite that loaders do not notice, such as removing an earlier duplicate key
///     (loaders keep the last value) or putting the keys of a mapping in order, names the differences it needs
///     here; the check then ignores them for the passes in which that rule's fixes are applied.
/// </remarks>
[Flags]
internal enum DataRelaxation
{
    /// <summary>
    ///     No difference is allowed: the data must be identical.
    /// </summary>
    None = 0,

    /// <summary>
    ///     The order of the keys of a mapping may change.
    /// </summary>
    KeyOrder = 1,

    /// <summary>
    ///     A key that occurs more than once in a mapping counts once, with the value of its last occurrence.
    /// </summary>
    DuplicateKeys = 2
}
