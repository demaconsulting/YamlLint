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
///     A problem that the fixing run did not fix, with the reason: a fix that the engine refused because it would have
///     changed the loaded data of the file or, for a long line, would have added a problem or kept the line too long;
///     or a problem that its rule cannot fix and explains, such as a long line in a literal block scalar.
/// </summary>
/// <remarks>
///     The problem stays in the remaining problems of the file. The position is the one that the linter reported
///     in the text of the last pass, or of the fixed text for a problem that its rule explains. The record is immutable
///     and safe for concurrent use.
/// </remarks>
/// <param name="RuleId">The identifier of the rule whose problem was not fixed.</param>
/// <param name="Line">The 1-based line of the problem in the text of the pass.</param>
/// <param name="Column">The 1-based column of the problem in the text of the pass.</param>
/// <param name="Message">The message of the problem, using the wording of yamllint.</param>
/// <param name="Reason">Why the problem was not fixed, in words for a user.</param>
public sealed record RefusedFix(string RuleId, int Line, int Column, string Message, string Reason);
