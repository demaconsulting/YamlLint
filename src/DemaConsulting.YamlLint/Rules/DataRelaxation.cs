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
///     The differences in the loaded data that an unsafe fix is allowed to cause, because the rule declares them.
/// </summary>
/// <remarks>
///     The parse-equivalence check that guards every pass compares the data before and after exactly, under both
///     YAML 1.1 and YAML 1.2 (core schema) resolution. A safe fix never declares a relaxation. The fix of a rule
///     that is applied only with the unsafe-fixes option may declare the differences it needs here; the check then
///     ignores exactly those for the passes in which that rule's fixes are applied.
/// </remarks>
[Flags]
internal enum DataRelaxation
{
    /// <summary>
    ///     No difference is allowed: the data must be identical under YAML 1.1 and YAML 1.2.
    /// </summary>
    None = 0,

    /// <summary>
    ///     The order of the keys of a mapping may change.
    /// </summary>
    KeyOrder = 1,

    /// <summary>
    ///     The data must stay identical under YAML 1.1, but may differ under YAML 1.2: the fix rewrites how a value
    ///     is written (<c>yes</c> to <c>true</c>, <c>0755</c> to <c>493</c>) and keeps what yamllint's loader reads.
    /// </summary>
    Yaml12Values = 2
}

