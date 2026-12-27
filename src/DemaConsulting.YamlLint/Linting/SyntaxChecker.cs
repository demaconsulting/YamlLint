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

using DemaConsulting.YamlLint.Rules;
using SharpYaml;
using SharpYaml.Events;

namespace DemaConsulting.YamlLint.Linting;

/// <summary>
///     Checks that a text is well-formed YAML and reports the first syntax error with its position.
/// </summary>
/// <remarks>
///     <para>
///         The check reads every event of the YAML stream with the SharpYaml parser, which does not build a
///         node model and therefore accepts duplicate keys and undefined aliases (those are the business of
///         later rules). The first error ends the check: yamllint also reports only the first syntax error,
///         because the parser cannot recover. The parser refuses a document that is nested deeper than
///         <see cref="TokenFailure.MaxNestingDepth"/> levels, as a syntax error with its position.
///     </para>
///     <para>
///         SharpYaml reports most errors as a <see cref="YamlException"/> with the position and the reason of
///         the error; the problem keeps the reason, in the lower-case style of yamllint and without a final
///         period, for example <c>syntax error: while parsing a block mapping, did not find expected key</c>.
///         Some failures are other exceptions that carry neither a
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
internal static class SyntaxChecker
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

        var parsed = ParsedEvents.Read(document.Text);
        var relaxed = parsed.Relaxed;
        Mark lastEnd = default;

        // The collections that are open, each with whether it is a flow collection and where it started
        var open = new List<(bool IsFlow, Mark Start)>();

        // Advance to the end of the stream; the parser failed at the first error
        foreach (var current in parsed.Events)
        {
            lastEnd = relaxed.ToOriginal(current.End);
            Track(current, relaxed, open);
        }

        switch (parsed.Failure)
        {
            case null:
                return PyYamlFailure(document);
            case YamlException exception:
                var reason = string.IsNullOrEmpty(exception.Reason) ? exception.Message : exception.Reason;
                var start = relaxed.ToOriginal(exception.Start);
                if (IsQuotedScalarIndentation(reason))
                {
                    return DescribeQuotedScalarIndentation(document, start, open);
                }

                // The token view has applied what PyYAML rejects (a tab, a malformed directive): when that comes first,
                // or where the reader failed, it is the failure that yamllint reports
                if (document.Tokens.Failure is { } scanner && scanner.Position.Index <= Math.Max(start.Index, document.Tokens.RejectedEnd))
                {
                    return new RuleFinding(scanner.Position.Line, scanner.Position.Column, $"syntax error: {scanner.Message}");
                }

                // The scanner of PyYAML holds back a plain scalar that spans lines when a colon follows it, and meets
                // the failure before it can tell that the scalar is a key; so the failure has no position near the text
                // that holds the collection open. It is reported where the text stopped making sense, and names the
                // collection, as the check has always done
                if (IsUnclosedFlowCollection(reason) && start.Index < document.Text.Length && document.Text[start.Index] == ':')
                {
                    if (parsed.Events.Count > 0 && parsed.Events[^1] is Scalar)
                    {
                        // The last scalar is the start of an entry that the scanner has not resolved
                        lastEnd = parsed.Events.Count > 1 ? relaxed.ToOriginal(parsed.Events[^2].End) : default;
                    }

                    return At(lastEnd, DescribeUnknown(open));
                }

                return At(
                    start,
                    $"syntax error: {TokenFailure.DescribeReason(reason, document.Text, start.Index)}");
            default:
                // The parser gives no position and no reason (or rejects a tag that is not a URI, or fails in a way that
                // it does not document): the end of the last event is where the text stopped making sense, and the
                // open collections say what the parser was in the middle of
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
    /// <param name="relaxed">The text that the parser read, to map the marks of the event to the text.</param>
    /// <param name="open">The open collections, innermost last.</param>
    private static void Track(ParsingEvent parsingEvent, RelaxedText relaxed, List<(bool IsFlow, Mark Start)> open)
    {
        switch (parsingEvent)
        {
            case SequenceStart sequence:
                open.Add((sequence.Style == YamlStyle.Flow, relaxed.ToOriginal(sequence.Start)));
                break;
            case MappingStart mapping:
                open.Add((mapping.Style == YamlStyle.Flow, relaxed.ToOriginal(mapping.Start)));
                break;
            case SequenceEnd or MappingEnd when open.Count > 0:
                open.RemoveAt(open.Count - 1);
                break;
        }
    }

    /// <summary>
    ///     Tells whether the reason of a parser exception is the one for a continuation line of a quoted scalar
    ///     that is not indented more than its parent block collection.
    /// </summary>
    /// <param name="reason">The reason of the exception.</param>
    /// <returns><see langword="true"/> for the wrong-indentation failure of a multi-line quoted scalar.</returns>
    private static bool IsQuotedScalarIndentation(string reason) =>
        string.Equals(reason, RelaxedText.QuotedIndentReason, StringComparison.Ordinal);

    /// <summary>
    ///     Tells whether the reason of a parser exception is the one for a flow collection that is not closed where the
    ///     parser needs a comma or the closing indicator.
    /// </summary>
    /// <param name="reason">The reason of the exception.</param>
    /// <returns><see langword="true"/> for the failure of a flow sequence or a flow mapping that is not closed.</returns>
    private static bool IsUnclosedFlowCollection(string reason) =>
        reason.StartsWith("While parsing a flow ", StringComparison.Ordinal)
        && reason.Contains("did not find expected ','", StringComparison.Ordinal);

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
        // The scalar has to be indented more than the innermost block collection; a column of a mark counts from 0
        var parentIndent = -1;
        for (var i = open.Count - 1; i >= 0; i--)
        {
            if (!open[i].IsFlow)
            {
                parentIndent = open[i].Start.Column;
                break;
            }
        }

        RuleFinding? first = null;
        for (var number = start.Line + 2; number <= document.Lines.Count; number++)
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
                       $"{start.Line + 1}, column {start.Column + 1} " +
                       "(a ']', '}' or ',' may be missing)";
            }
        }

        return UnknownReason;
    }

    /// <summary>
    ///     Builds the finding for an error at a mark.
    /// </summary>
    /// <param name="mark">The position of the error; the line and the column of a mark count from 0.</param>
    /// <param name="message">The message of the finding.</param>
    /// <returns>The finding at the 1-based line and column of the mark.</returns>
    private static RuleFinding At(Mark mark, string message) =>
        new(Math.Max(0, mark.Line) + 1, Math.Max(0, mark.Column) + 1, message);
}
