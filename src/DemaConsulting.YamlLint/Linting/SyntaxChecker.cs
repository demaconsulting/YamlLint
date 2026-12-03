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
///         YamlDotNet reports most errors as a <see cref="YamlException"/> with the position and the reason of
///         the error; the problem keeps the reason, in the lower-case style of yamllint and without a final
///         period, for example <c>syntax error: while parsing a block mapping, did not find expected key</c>.
///         Some scanner failures are plain <see cref="InvalidOperationException"/> instances that carry neither a
///         position nor a reason; they are reported at the end of the last event that was read, or at line 1,
///         column 1 when nothing was read, with a reason that is derived from what the parser had read: when a
///         flow collection (<c>[</c> or <c>{</c>) was still open, the reason names where it started. The position
///         of an error caused by tab indentation is coarse. A continuation line of a multi-line double-quoted scalar
///         that is not indented more than its parent collection (YAML 1.2 rejects it, the reader reports only the
///         start of the scalar, and PyYAML accepts it) is reported at that continuation line with an actionable
///         reason. When the YAML reader accepts the text, one more check
///         reads the token view for text that PyYAML, and so yamllint, rejects (see <see cref="PyYamlStrictness"/>);
///         such a text is reported with the position and the reason of PyYAML. The unit is
///         stateless and safe for concurrent use; it is synchronous and cannot be canceled.
///     </para>
/// </remarks>
internal static partial class SyntaxChecker
{
    /// <summary>
    ///     The message of a syntax problem whose reason is unknown.
    /// </summary>
    private const string UnknownReason = "syntax error: the text is not valid YAML";

    /// <summary>
    ///     The message of a continuation line of a quoted scalar that is not indented more than its key.
    /// </summary>
    private const string QuotedScalarIndentationMessage =
        "syntax error: continuation line of a quoted scalar must be indented more than its key";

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
        return Check(SourceDocument.Create(text));
    }

    /// <summary>
    ///     Checks a document for YAML syntax errors.
    /// </summary>
    /// <param name="document">The document to check. Must not be <see langword="null"/>.</param>
    /// <returns>
    ///     The first syntax error with a message of the form <c>syntax error: ...</c>, or <see langword="null"/>
    ///     when the text of the document is well-formed YAML.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="document"/> is <see langword="null"/>.</exception>
    public static RuleFinding? Check(SourceDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        var text = document.Text;
        using var reader = new StringReader(text);
        var parser = new Parser(reader);
        Mark lastEnd = new(0, 1, 1);

        // The collections that are open, each with whether it is a flow collection and where it started
        var open = new List<(bool IsFlow, Mark Start)>();
        try
        {
            // Advance to the end of the stream; the parser throws at the first error
            while (parser.MoveNext())
            {
                if (parser.Current is { } current)
                {
                    lastEnd = current.End;
                    Track(current, open);
                }
            }

            return PyYamlFailure(document);
        }
        catch (YamlException exception)
        {
            return IsQuotedScalarIndentation(exception.Message)
                ? DescribeQuotedScalarIndentation(document, exception.Start, open)
                : At(exception.Start, Describe(exception.Message));
        }
        catch (Exception exception) when (TokenFailure.IsParserFailure(exception))
        {
            // The scanner gives no position and no reason (or rejects a tag with an argument exception, or fails
            // in a way that it does not document): the end of the last event is where the text stopped making
            // sense, and the open collections say what the parser was in the middle of
            return At(lastEnd, DescribeUnknown(open));
        }
    }

    /// <summary>
    ///     Finds the first place where PyYAML, and so yamllint, rejects text that the YAML reader accepted.
    /// </summary>
    /// <remarks>
    ///     The reader follows YAML 1.2 and yamllint follows YAML 1.1, so the unit that closes the difference
    ///     (<see cref="PyYamlStrictness"/>) reports the text that PyYAML does not read: a failure of the parser,
    ///     or a failure of the scanner that the token view stopped at. The earlier of the two is the one that
    ///     yamllint reports.
    /// </remarks>
    /// <param name="document">The document that the reader accepted.</param>
    /// <returns>The finding at the first such place, or <see langword="null"/> when PyYAML accepts the text too.</returns>
    private static RuleFinding? PyYamlFailure(SourceDocument document)
    {
        var parser = PyYamlStrictness.FindParserFailure(document);
        var scanner = document.Tokens.Failure;
        var failure = parser is not null && (scanner is null || parser.Position.Index <= scanner.Position.Index)
            ? parser
            : scanner;
        return failure is null
            ? null
            : new RuleFinding(failure.Position.Line, failure.Position.Column, $"syntax error: {failure.Message}");
    }

    /// <summary>
    ///     Records the opening or closing of a collection.
    /// </summary>
    /// <param name="parsingEvent">The event that was read.</param>
    /// <param name="open">The open collections, innermost last.</param>
    private static void Track(ParsingEvent parsingEvent, List<(bool IsFlow, Mark Start)> open)
    {
        switch (parsingEvent)
        {
            case SequenceStart sequence:
                open.Add((sequence.Style == SequenceStyle.Flow, sequence.Start));
                break;
            case MappingStart mapping:
                open.Add((mapping.Style == MappingStyle.Flow, mapping.Start));
                break;
            case SequenceEnd or MappingEnd when open.Count > 0:
                open.RemoveAt(open.Count - 1);
                break;
        }
    }

    /// <summary>
    ///     Tells whether the message of a parser exception is the one for a continuation line of a double-quoted
    ///     scalar that is not indented more than its parent block collection.
    /// </summary>
    /// <param name="exceptionMessage">The message of the exception.</param>
    /// <returns><see langword="true"/> for the wrong-indentation failure of a multi-line double-quoted scalar.</returns>
    private static bool IsQuotedScalarIndentation(string exceptionMessage) =>
        exceptionMessage.Contains("multi-line double-quoted scalar, found wrong indentation", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    ///     Builds the finding for a double-quoted scalar whose continuation line is not indented more than the
    ///     block collection that holds it.
    /// </summary>
    /// <remarks>
    ///     The reader reports the start of the scalar and the reason of YAML 1.2, which says nothing about what to
    ///     change. The finding is placed on the first continuation line that is not indented more than the
    ///     collection (or the first continuation line with content when none can be told), at its first character.
    /// </remarks>
    /// <param name="document">The document that is checked.</param>
    /// <param name="start">The position where the reader reports the scalar.</param>
    /// <param name="open">The collections that are open, innermost last.</param>
    /// <returns>The finding with the actionable message.</returns>
    private static RuleFinding DescribeQuotedScalarIndentation(
        SourceDocument document,
        Mark start,
        List<(bool IsFlow, Mark Start)> open)
    {
        // The scalar has to be indented more than the innermost block collection; a column is 1-based
        var parentIndent = -1;
        for (var i = open.Count - 1; i >= 0; i--)
        {
            if (!open[i].IsFlow)
            {
                parentIndent = (int)open[i].Start.Column - 1;
                break;
            }
        }

        RuleFinding? first = null;
        for (var number = (int)start.Line + 1; number <= document.Lines.Count; number++)
        {
            var text = document.Lines[number - 1].Text;
            var indent = text.Length - text.TrimStart(' ').Length;
            if (indent == text.Length)
            {
                continue;
            }

            var finding = new RuleFinding(number, indent + 1, QuotedScalarIndentationMessage);
            if (indent <= parentIndent)
            {
                return finding;
            }

            first ??= finding;
        }

        return first ?? At(start, QuotedScalarIndentationMessage);
    }

    /// <summary>
    ///     Builds the message for a failure that has no reason, from the collections that were open.
    /// </summary>
    /// <param name="open">The open collections, innermost last.</param>
    /// <returns>The message, prefixed with <c>syntax error: </c>.</returns>
    private static string DescribeUnknown(List<(bool IsFlow, Mark Start)> open)
    {
        // A flow collection that is still open is the usual cause: a bracket or brace that is never closed
        for (var i = open.Count - 1; i >= 0; i--)
        {
            if (open[i].IsFlow)
            {
                var start = open[i].Start;
                return $"syntax error: could not find the end of the flow collection that starts at line " +
                       $"{Math.Max(1, start.Line)}, column {Math.Max(1, start.Column)} " +
                       "(a ']', '}' or ',' may be missing)";
            }
        }

        return UnknownReason;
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
    /// <returns>
    ///     The reason without the position prefix, without line breaks and without a final period, starting with a
    ///     lower-case letter, prefixed with <c>syntax error: </c>.
    /// </returns>
    private static string Describe(string exceptionMessage)
    {
        var reason = PositionPrefix().Replace(exceptionMessage, string.Empty)
            .ReplaceLineEndings(" ")
            .Trim()
            .TrimEnd('.');
        if (reason.Length == 0)
        {
            return UnknownReason;
        }

        // yamllint words its reasons in lower case, and the parser starts its sentences with "While"
        if (char.IsUpper(reason[0]) && (reason.Length == 1 || !char.IsUpper(reason[1])))
        {
            reason = char.ToLowerInvariant(reason[0]) + reason[1..];
        }

        return $"syntax error: {reason}";
    }
}
