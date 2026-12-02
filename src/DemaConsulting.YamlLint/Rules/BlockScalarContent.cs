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
///     Finds the lines of a document that are the content of a block scalar (<c>|</c> or <c>&gt;</c>), where
///     every character, trailing spaces and blank lines included, is part of the loaded data.
/// </summary>
/// <remarks>
///     The fixes of the line-based rules use the result to leave such lines alone. The content of a block
///     scalar starts on the line after its header and ends where the scalar token ends, which includes the
///     blank lines after the last text line. The helper is stateless and safe for concurrent use.
/// </remarks>
internal static class BlockScalarContent
{
    /// <summary>
    ///     Gets the numbers of the lines that are content of a block scalar.
    /// </summary>
    /// <param name="document">The document. Must not be <see langword="null"/>.</param>
    /// <returns>The 1-based line numbers; empty when the document has no block scalar.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="document"/> is <see langword="null"/>.</exception>
    public static HashSet<int> Lines(SourceDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        var lines = new HashSet<int>();
        foreach (var token in document.Tokens.Tokens.Where(t => t.IsBlockScalar))
        {
            // The header is on the line of the token start; the content is every later line that starts before
            // the end of the token
            for (var number = token.Start.Line + 1; number <= document.Lines.Count; number++)
            {
                if (document.Lines[number - 1].StartIndex >= token.End.Index)
                {
                    break;
                }

                lines.Add(number);
            }
        }

        return lines;
    }

    /// <summary>
    ///     Gets the token of the block scalar whose content contains a line.
    /// </summary>
    /// <param name="document">The document. Must not be <see langword="null"/>.</param>
    /// <param name="lineNumber">The 1-based line number.</param>
    /// <returns>The scalar token, or <see langword="null"/> when the line is not content of a block scalar.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="document"/> is <see langword="null"/>.</exception>
    public static SourceToken? TokenOf(SourceDocument document, int lineNumber)
    {
        ArgumentNullException.ThrowIfNull(document);

        return document.Tokens.Tokens.FirstOrDefault(token =>
            token.IsBlockScalar
            && token.Start.Line < lineNumber
            && lineNumber <= document.Lines.Count
            && document.Lines[lineNumber - 1].StartIndex < token.End.Index);
    }
}
