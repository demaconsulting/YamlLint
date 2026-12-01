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
///     How much of what a rule reports the fixing engine can fix.
/// </summary>
/// <remarks>
///     The value is the one that the help card of the rule states as <c>Fixable: yes</c>, <c>partial</c>, or
///     <c>no</c>. It describes the design of the fix, not the outcome for one file: a fix that would change the
///     loaded data of a file is always refused, whatever the rule's fixability is.
/// </remarks>
public enum RuleFixability
{
    /// <summary>
    ///     The rule has no fix; the problems it reports have to be fixed by hand.
    /// </summary>
    None = 0,

    /// <summary>
    ///     The rule fixes most of its problems; some kinds of problem, which the help card of the rule lists,
    ///     are left for the user.
    /// </summary>
    Partial = 1,

    /// <summary>
    ///     The rule has a fix for every problem it reports.
    /// </summary>
    Full = 2
}
