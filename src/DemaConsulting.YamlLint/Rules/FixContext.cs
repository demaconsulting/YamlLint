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
///     What a fixable rule needs to know about the document besides its text.
/// </summary>
/// <remarks>
///     The context is a record so that later fixes can ask for more information without changing the
///     signature of every rule. It is immutable and safe for concurrent use.
/// </remarks>
/// <param name="NewLine">
///     The line terminator that a fix writes when it adds a line: the terminator that the document already
///     uses, so that a fix does not mix line-ending styles.
/// </param>
internal sealed record FixContext(string NewLine)
{
    /// <summary>
    ///     Gets the context of a document that has no line break yet: line feeds are written.
    /// </summary>
    public static FixContext Default { get; } = new("\n");

    /// <summary>
    ///     Creates the context of a document.
    /// </summary>
    /// <param name="document">The document. Must not be <see langword="null"/>.</param>
    /// <returns>The context; its terminator is the one of the first line that has one, or a line feed.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="document"/> is <see langword="null"/>.</exception>
    public static FixContext For(SourceDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        // The first terminator decides: a document of mixed endings is normalized by the new-lines rule
        var terminated = document.Lines.FirstOrDefault(line => line.Terminator.Length > 0);
        return terminated is null ? Default : new FixContext(terminated.Terminator);
    }
}
