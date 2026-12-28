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

namespace DemaConsulting.YamlLint.Rules;

/// <summary>
///     Where and why the YAML scanner stopped before the end of the text.
/// </summary>
/// <remarks>
///     The failure is data, not an exception: a text that is not well-formed YAML still has the tokens that
///     were read before the scanner stopped. The message is diagnostic text for tests and logs; no type of the
///     YAML library is exposed. Instances are immutable and safe for concurrent use.
/// </remarks>
internal sealed partial class TokenFailure
{
    /// <summary>
    ///     The deepest nesting of collections that the YAML parser accepts, in levels of mappings and sequences.
    /// </summary>
    /// <remarks>
    ///     SharpYaml refuses a deeper document with a positioned error; its own default is 64 levels. The limit is
    ///     set here, above that default, so that valid documents that are nested deeper than 64 levels are still
    ///     linted, and below the depth at which the recursive readers of the data of a document (the data snapshot
    ///     of the fix guard) would exhaust the stack. A document nested deeper is reported as a syntax error.
    /// </remarks>
    public const int MaxNestingDepth = 1000;

    /// <summary>
    ///     Initializes a new instance of the <see cref="TokenFailure"/> class.
    /// </summary>
    /// <param name="position">The position where the scanner stopped.</param>
    /// <param name="message">The reason of the failure. Must not be <see langword="null"/>.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="message"/> is <see langword="null"/>.</exception>
    public TokenFailure(SourcePosition position, string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        Position = position;
        Message = message;
    }

    /// <summary>
    ///     Gets the position where the scanner stopped.
    /// </summary>
    public SourcePosition Position { get; }

    /// <summary>
    ///     Gets the reason of the failure, for diagnostics.
    /// </summary>
    public string Message { get; }

    /// <summary>
    ///     Determines whether an exception that the YAML library throws while it scans or parses a text is a
    ///     failure of that text, which the callers turn into a problem or a refusal, and never let escape.
    /// </summary>
    /// <param name="exception">The exception. Must not be <see langword="null"/>.</param>
    /// <returns>
    ///     <see langword="true"/> for every exception except the ones that say the process is in trouble (out of
    ///     memory, an access violation): the library signals a bad text with a
    ///     <c>YamlException</c>, a plain <see cref="InvalidOperationException"/>, an
    ///     <see cref="ArgumentException"/> (a tag that is not a valid URI), and sometimes with other exception types
    ///     for text that it does not expect.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="exception"/> is <see langword="null"/>.</exception>
    public static bool IsParserFailure(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return exception is not (OutOfMemoryException or AccessViolationException or OperationCanceledException);
    }

    /// <summary>
    ///     The reason of the YAML reader for a character that cannot start a token, which does not name the character.
    /// </summary>
    private const string CannotStartReason = "While scanning for the next token, find character that cannot start any token.";

    /// <summary>
    ///     The prefix of a <c>YamlException</c> message that holds the start and end marks, which a failure reports as
    ///     line and column instead.
    /// </summary>
    /// <returns>The pattern that matches the position prefix.</returns>
    [GeneratedRegex(@"^\(Lin: \d+, Col: \d+, Chr: \d+\) - \(Lin: \d+, Col: \d+, Chr: \d+\): ", RegexOptions.CultureInvariant)]
    private static partial Regex PositionPrefix();

    /// <summary>
    ///     Puts back the words of libyaml where SharpYaml words a reason differently: <c>found</c> for <c>find</c>
    ///     (<c>While scanning a quoted scalar, found unexpected end of stream</c>) and the misspelled <c>intendation</c>.
    /// </summary>
    /// <param name="reason">The reason of the reader.</param>
    /// <returns>The reason with the words of libyaml.</returns>
    public static string NormalizeWording(string reason)
    {
        ArgumentNullException.ThrowIfNull(reason);

        // The words of the reader before SharpYaml for a quoted scalar whose continuation line is not indented
        if (string.Equals(reason, ParsedEvents.QuotedIndentReason, StringComparison.Ordinal))
        {
            return "While scanning a multi-line double-quoted scalar, found wrong indentation.";
        }

        return reason
            .Replace(", find ", ", found ", StringComparison.Ordinal)
            .Replace("intendation", "indentation", StringComparison.Ordinal);
    }

    /// <summary>
    ///     Builds the reason of a failure of the YAML reader in the words that yamllint users know.
    /// </summary>
    /// <remarks>
    ///     The reasons of SharpYaml are those of libyaml with a few differences, which are put back (see
    ///     <see cref="NormalizeWording"/>). In a flow collection the character that cannot start a token is named, as PyYAML
    ///     does, without the part of the sentence that names the scanning step. The result starts with a lower-case letter
    ///     and has no final period and no line breaks, as the reasons of yamllint.
    /// </remarks>
    /// <param name="reason">The reason of the reader, possibly with the position prefix of its message.</param>
    /// <param name="text">The text that was read.</param>
    /// <param name="index">The offset of the failure in <paramref name="text"/>.</param>
    /// <returns>The reason; <c>the text is not valid YAML</c> when the reader gave none.</returns>
    public static string DescribeReason(string reason, string text, int index)
    {
        ArgumentNullException.ThrowIfNull(reason);
        ArgumentNullException.ThrowIfNull(text);

        var stripped = PositionPrefix().Replace(reason, string.Empty);
        if (string.Equals(stripped, CannotStartReason, StringComparison.Ordinal) && index >= 0 && index < text.Length
            && IsInsideFlow(text, index))
        {
            // PyYAML names the character, without the step of the scanner, in a flow collection
            var character = text[index] switch
            {
                '\t' => "\\t",
                '\n' => "\\n",
                '\r' => "\\r",
                var other => other.ToString()
            };
            stripped = $"found character '{character}' that cannot start any token";
        }

        var result = NormalizeWording(stripped)
            .ReplaceLineEndings(" ")
            .Trim()
            .TrimEnd('.');
        if (result.Length == 0)
        {
            return "the text is not valid YAML";
        }

        // yamllint words its reasons in lower case, and the reader starts its sentences with "While"
        return char.IsUpper(result[0]) && (result.Length == 1 || !char.IsUpper(result[1]))
            ? char.ToLowerInvariant(result[0]) + result[1..]
            : result;
    }

    /// <summary>
    ///     Determines whether an offset is inside a flow collection, by counting the brackets and braces before it
    ///     outside quoted scalars and comments.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The offset.</param>
    /// <returns><see langword="true"/> when more collections were opened than closed before the offset.</returns>
    private static bool IsInsideFlow(string text, int index)
    {
        var end = Math.Min(index, text.Length);
        var depth = 0;
        var i = 0;
        while (i < end)
        {
            var current = text[i];
            var afterBreak = i == 0 || text[i - 1] is ' ' or '\t' or '\n' or '\r' or '[' or '{' or ',' or ':' or '-';
            if (current == '#' && (i == 0 || text[i - 1] is ' ' or '\t' or '\n' or '\r'))
            {
                while (i < end && text[i] is not ('\n' or '\r'))
                {
                    i++;
                }

                continue;
            }

            if (afterBreak && current is '"' or '\'')
            {
                i = SkipQuoted(text, i, end);
                continue;
            }

            if (current is '[' or '{')
            {
                depth++;
            }
            else if (current is ']' or '}' && depth > 0)
            {
                depth--;
            }

            i++;
        }

        return depth > 0;
    }

    /// <summary>
    ///     Skips a quoted scalar.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="start">The offset of the opening quote.</param>
    /// <param name="end">The offset where the search stops.</param>
    /// <returns>The offset after the closing quote, or <paramref name="end"/>.</returns>
    private static int SkipQuoted(string text, int start, int end)
    {
        var quote = text[start];
        var i = start + 1;
        while (i < end)
        {
            if (quote == '"' && text[i] == '\\')
            {
                i += 2;
                continue;
            }

            if (text[i] == quote)
            {
                if (quote == '\'' && i + 1 < end && text[i + 1] == '\'')
                {
                    i += 2;
                    continue;
                }

                return i + 1;
            }

            i++;
        }

        return end;
    }
}
