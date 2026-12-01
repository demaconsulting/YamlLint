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

using System.Text.RegularExpressions;
using DemaConsulting.YamlLint.Rules;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace DemaConsulting.YamlLint.Linting;

/// <summary>
///     Checks that a text is well-formed YAML and reports the first syntax error with its position.
/// </summary>
/// <remarks>
///     <para>
///         The check reads every event of the YAML stream with the YamlDotNet parser, which does not build a
///         node model and therefore accepts duplicate keys and undefined aliases (those are the business of
///         later rules). The first error ends the check: yamllint also reports only the first syntax error,
///         because the parser cannot recover.
///     </para>
///     <para>
///         YamlDotNet reports most errors as a <see cref="YamlException"/> with the position of the error.
///         Some scanner failures are plain <see cref="InvalidOperationException"/> instances without a
///         position; they are reported at the end of the last event that was read, or at line 1, column 1
///         when nothing was read, with a generic message because the exception carries no usable one. The
///         position of an error caused by tab indentation is coarse. The unit is
///         stateless and safe for concurrent use; it is synchronous and cannot be canceled.
///     </para>
/// </remarks>
internal static partial class SyntaxChecker
{
    /// <summary>
    ///     The prefix of a <see cref="YamlException"/> message that holds the start and end marks, which the
    ///     problem reports as line and column instead.
    /// </summary>
    /// <returns>The pattern that matches the position prefix.</returns>
    [GeneratedRegex(@"^\(Line: \d+, Col: \d+, Idx: \d+\) - \(Line: \d+, Col: \d+, Idx: \d+\): ", RegexOptions.CultureInvariant)]
    private static partial Regex PositionPrefix();

    /// <summary>
    ///     Checks a text for YAML syntax errors.
    /// </summary>
    /// <param name="text">The text to check, without a byte order mark. Must not be <see langword="null"/>.</param>
    /// <returns>
    ///     The first syntax error with a message of the form <c>syntax error: ...</c>, or <see langword="null"/>
    ///     when the text is well-formed YAML (the empty text and a text of only comments are well-formed).
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="text"/> is <see langword="null"/>.</exception>
    public static RuleFinding? Check(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var parser = new Parser(new StringReader(text));
        Mark lastEnd = new(0, 1, 1);
        try
        {
            // Advance to the end of the stream; the parser throws at the first error
            while (parser.MoveNext())
            {
                if (parser.Current is { } current)
                {
                    lastEnd = current.End;
                }
            }

            return null;
        }
        catch (YamlException exception)
        {
            return At(exception.Start, Describe(exception.Message));
        }
        catch (InvalidOperationException)
        {
            // The scanner gives no position and no usable message: the end of the last event is where the
            // text stopped making sense
            return At(lastEnd, "syntax error: the text is not valid YAML");
        }
    }

    /// <summary>
    ///     Builds the finding for an error at a mark.
    /// </summary>
    /// <param name="mark">The position of the error.</param>
    /// <param name="message">The message of the finding.</param>
    /// <returns>The finding at the 1-based line and column of the mark.</returns>
    private static RuleFinding At(Mark mark, string message) =>
        new((int)Math.Max(1, mark.Line), (int)Math.Max(1, mark.Column), message);

    /// <summary>
    ///     Builds the message of a syntax problem from the message of an exception.
    /// </summary>
    /// <param name="exceptionMessage">The message of the exception, which may start with the position.</param>
    /// <returns>The message without the position prefix and without line breaks, prefixed with <c>syntax error: </c>.</returns>
    private static string Describe(string exceptionMessage)
    {
        var reason = PositionPrefix().Replace(exceptionMessage, string.Empty)
            .ReplaceLineEndings(" ")
            .Trim();
        return reason.Length == 0 ? "syntax error: the text is not valid YAML" : $"syntax error: {reason}";
    }
}
