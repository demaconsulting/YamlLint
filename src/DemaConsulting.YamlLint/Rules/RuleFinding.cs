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
///     A finding of a lint rule: where in a document the rule found a violation and what it says about it.
/// </summary>
/// <remarks>
///     Rules know nothing about severity levels, files, or settings; they only report findings. The linting
///     engine adds the level, the file, and the rule identifier. A finding is an immutable value and is safe
///     for concurrent use.
/// </remarks>
/// <param name="Line">The 1-based line number of the finding.</param>
/// <param name="Column">The 1-based column number of the finding, counted in characters of the line.</param>
/// <param name="Message">The message that describes the violation, using the wording of yamllint.</param>
internal readonly record struct RuleFinding(int Line, int Column, string Message);
