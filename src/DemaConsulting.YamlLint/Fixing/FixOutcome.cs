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

using DemaConsulting.YamlLint.Linting;

namespace DemaConsulting.YamlLint.Fixing;

/// <summary>
///     What the fixing loop produced for one document.
/// </summary>
/// <remarks>
///     The record carries the lists of the loop without copying them; <see cref="YamlFixer"/> turns it into the
///     public, immutable <see cref="FixedFile"/>.
/// </remarks>
/// <param name="Text">The text after the last pass.</param>
/// <param name="Passes">The number of passes that changed the text.</param>
/// <param name="ReachedPassLimit">Whether the loop stopped at the pass limit with fixes left.</param>
/// <param name="Applied">The fixes that were applied.</param>
/// <param name="Refused">The fixes of the last attempt that were refused.</param>
/// <param name="Remaining">The problems of the text after the last pass.</param>
internal sealed record FixOutcome(
    string Text,
    int Passes,
    bool ReachedPassLimit,
    List<AppliedFix> Applied,
    List<RefusedFix> Refused,
    IReadOnlyList<LintProblem> Remaining);
