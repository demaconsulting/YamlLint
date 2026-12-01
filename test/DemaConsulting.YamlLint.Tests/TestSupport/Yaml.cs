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

namespace DemaConsulting.YamlLint.Tests.TestSupport;

/// <summary>
///     Builds YAML test text from lines so that invisible details (line endings, trailing spaces, a missing
///     final line feed) are explicit in the test code instead of hidden in string literals.
/// </summary>
/// <remarks>
///     Deliberately bad YAML must never be stored in <c>.yaml</c> files of this repository, because the
///     repository lints its own YAML files. Tests therefore build their documents with these helpers and
///     never put trailing whitespace inside a literal, which editors and formatters would strip.
/// </remarks>
internal static class Yaml
{
    /// <summary>
    ///     Builds a document whose every line ends with a line feed.
    /// </summary>
    /// <param name="lines">The lines without terminators.</param>
    /// <returns>The lines, each followed by <c>"\n"</c>; the empty text for no lines.</returns>
    public static string Lines(params string[] lines) => string.Concat(lines.Select(line => line + "\n"));

    /// <summary>
    ///     Builds a document whose every line ends with a carriage return and a line feed.
    /// </summary>
    /// <param name="lines">The lines without terminators.</param>
    /// <returns>The lines, each followed by <c>"\r\n"</c>; the empty text for no lines.</returns>
    public static string LinesCrlf(params string[] lines) => string.Concat(lines.Select(line => line + "\r\n"));

    /// <summary>
    ///     Builds a document whose lines are separated by line feeds but whose last line has no terminator.
    /// </summary>
    /// <param name="lines">The lines without terminators.</param>
    /// <returns>The lines joined by <c>"\n"</c> with no final line feed.</returns>
    public static string LinesWithoutFinalNewline(params string[] lines) => string.Join("\n", lines);

    /// <summary>
    ///     Builds a run of spaces, to make trailing or leading spaces explicit in a test.
    /// </summary>
    /// <param name="count">The number of spaces.</param>
    /// <returns>A text of <paramref name="count"/> spaces.</returns>
    public static string Spaces(int count) => new(' ', count);
}
