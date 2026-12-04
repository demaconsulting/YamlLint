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
///     Whether the fixes of a rule are applied by default or only when the caller opts in to unsafe fixes.
/// </summary>
/// <remarks>
///     A safe fix changes formatting only: the data that the file loads to is identical under YAML 1.1 and
///     YAML 1.2. An unsafe fix changes how a value is written or in what order the keys of a mapping are; the
///     fixing engine applies it only when <c>FixOptions.UnsafeFixes</c> is set, and even then only within the
///     differences that the rule declares. A safe rule may mark a single fix as unsafe (<c>RuleFix.Safety</c>) when
///     that fix changes how a value is written but keeps the data identical; the engine applies such a fix only with
///     unsafe fixes too. A rule without a fix is always <see cref="Safe"/>, which has no meaning for it.
/// </remarks>
public enum FixSafety
{
    /// <summary>
    ///     The fixes of the rule change formatting only and are applied by default.
    /// </summary>
    Safe = 0,

    /// <summary>
    ///     The fixes of the rule change how a value is written, or the order of the keys, and are applied only
    ///     when unsafe fixes are enabled.
    /// </summary>
    Unsafe = 1
}
