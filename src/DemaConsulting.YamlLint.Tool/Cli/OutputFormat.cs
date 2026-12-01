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

namespace DemaConsulting.YamlLint.Tool.Cli;

/// <summary>
///     The formats in which the problems of a lint run can be reported with <c>--format</c>.
/// </summary>
internal enum OutputFormat
{
    /// <summary>
    ///     Human-readable text: problems grouped by file, a summary, and pointers to the rule help.
    /// </summary>
    Standard,

    /// <summary>
    ///     One line per problem in the form <c>file:line:column: [level] message (rule)</c>, with nothing else.
    /// </summary>
    Parsable,

    /// <summary>
    ///     One GitHub Actions workflow command per problem, which GitHub shows as an annotation.
    /// </summary>
    GitHub,

    /// <summary>
    ///     One JSON object with the problems, the failures, and a summary, for programs and AI agents.
    /// </summary>
    Json
}
