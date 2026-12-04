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
/// <param name="MaxLineLength">
///     The longest line, in code points, that the <c>line-length</c> rule allows, so that a fix that writes new
///     lines does not write lines that the rule would report; <see cref="Unlimited"/> when the rule is off.
/// </param>
internal sealed record FixContext(string NewLine, int MaxLineLength = FixContext.Unlimited)
{
    /// <summary>
    ///     The value of <see cref="MaxLineLength"/> when no rule limits the length of a line.
    /// </summary>
    public const int Unlimited = int.MaxValue / 4;

    /// <summary>
    ///     Gets the context of a document that has no line break yet: line feeds are written.
    /// </summary>
    public static FixContext Default { get; } = new("\n");

    /// <summary>
    ///     Gets the most blank lines in a row that the <c>empty-lines</c> rule allows, so that a fix that writes
    ///     blank lines does not write a run that the rule would report; <see cref="Unlimited"/> when the rule is off.
    /// </summary>
    public int MaxEmptyLines { get; init; } = Unlimited;

    /// <summary>
    ///     Gets whether the run applies unsafe fixes, so that a safe rule can prefer a fix that changes how a value
    ///     is written over a safe one when the user asked for it. The default is <see langword="false"/>.
    /// </summary>
    public bool UnsafeFixes { get; init; }

    /// <summary>
    ///     Creates the context of a document.
    /// </summary>
    /// <param name="document">The document. Must not be <see langword="null"/>.</param>
    /// <returns>The context; its terminator is the one of the first line that has one, or a line feed.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="document"/> is <see langword="null"/>.</exception>
    public static FixContext For(SourceDocument document) => For(document, Unlimited);

    /// <summary>
    ///     Creates the context of a document that is checked with a limit for the length of a line.
    /// </summary>
    /// <param name="document">The document. Must not be <see langword="null"/>.</param>
    /// <param name="maxLineLength">The longest allowed line, or <see cref="Unlimited"/>.</param>
    /// <returns>The context; its terminator is the one of the first line that has one, or a line feed.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="document"/> is <see langword="null"/>.</exception>
    public static FixContext For(SourceDocument document, int maxLineLength) =>
        For(document, maxLineLength, Unlimited, false);

    /// <summary>
    ///     Creates the context of a document that is checked with a limit for the length of a line and for the
    ///     number of blank lines in a row, in a run that does or does not apply unsafe fixes.
    /// </summary>
    /// <param name="document">The document. Must not be <see langword="null"/>.</param>
    /// <param name="maxLineLength">The longest allowed line, or <see cref="Unlimited"/>.</param>
    /// <param name="maxEmptyLines">The most blank lines allowed in a row, or <see cref="Unlimited"/>.</param>
    /// <param name="unsafeFixes">Whether the run applies unsafe fixes.</param>
    /// <returns>The context; its terminator is the one of the first line that has one, or a line feed.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="document"/> is <see langword="null"/>.</exception>
    public static FixContext For(SourceDocument document, int maxLineLength, int maxEmptyLines, bool unsafeFixes)
    {
        ArgumentNullException.ThrowIfNull(document);

        // The first terminator decides: a document of mixed endings is normalized by the new-lines rule
        var terminated = document.Lines.FirstOrDefault(line => line.Terminator.Length > 0);
        return new FixContext(terminated is null ? Default.NewLine : terminated.Terminator, maxLineLength)
        {
            MaxEmptyLines = maxEmptyLines,
            UnsafeFixes = unsafeFixes
        };
    }
}
