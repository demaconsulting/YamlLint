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

namespace DemaConsulting.YamlLint.Fixing;

/// <summary>
///     A fix that the fixing engine applied: which problem it removed and in which pass.
/// </summary>
/// <remarks>
///     The position is the one that the linter reported in the text of that pass. An earlier pass may have
///     changed the lines, so the position can differ from the one in the original file and from the one in the
///     fixed file. The record is immutable and safe for concurrent use.
/// </remarks>
/// <param name="RuleId">The identifier of the rule whose problem was fixed, such as <c>trailing-spaces</c>.</param>
/// <param name="Line">The 1-based line of the problem in the text of the pass.</param>
/// <param name="Column">The 1-based column of the problem in the text of the pass.</param>
/// <param name="Message">The message of the problem that was fixed, using the wording of yamllint.</param>
/// <param name="Pass">The 1-based number of the pass that applied the fix.</param>
public sealed record AppliedFix(string RuleId, int Line, int Column, string Message, int Pass);
