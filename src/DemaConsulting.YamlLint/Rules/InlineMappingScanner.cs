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
///     Recognizes a block mapping entry on one line whose value is a scalar without spaces, for the
///     <c>line-length</c> rule.
/// </summary>
/// <remarks>
///     The recognized form is: optional indentation, optional sequence markers (<c>- </c>), a key that is a plain,
///     single-quoted, or double-quoted scalar, a colon followed by a space or the end of the line, and a value that
///     is a plain, single-quoted, or double-quoted scalar, a block scalar header (<c>|</c> or <c>&gt;-</c>), or a
///     flow collection that holds an entry whose value is such a scalar. The key and the value are found by
///     scanning the text of the one line, without a YAML parser, so the rule does not depend on one. Anything else
///     (anchors, aliases, tags, explicit keys, comments, a missing value, a flow collection without an entry
///     whose value is a scalar, a quoted scalar that is not closed on the line, or a double-quoted scalar with an
///     escape sequence that YAML does not define, such as <c>\q</c>) is not recognized, so a line that is not valid
///     YAML never hides a line-length problem. The class is stateless and safe for concurrent use.
/// </remarks>
internal static class InlineMappingScanner
{
    /// <summary>
    ///     The characters that start something other than a scalar where a key or a value is expected.
    /// </summary>
    private const string NonScalarStarts = "#&*!|>[{]},%@`";

    /// <summary>
    ///     Determines whether a line is a block mapping entry whose value is a scalar that, together with
    ///     everything after it on the line, contains no space.
    /// </summary>
    /// <param name="text">The text of the line, without its terminator. Must not be <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when the line is such an entry; otherwise <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="text"/> is <see langword="null"/>.</exception>
    public static bool HasNonBreakableValue(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var index = SkipSequenceMarkers(text, SkipSpaces(text, 0));
        var afterKey = index < text.Length ? ScanKey(text, index) : -1;
        if (afterKey < 0)
        {
            return false;
        }

        // The key must be followed by a colon that ends the line or is followed by a space
        var colon = SkipSpaces(text, afterKey);
        if (colon >= text.Length || text[colon] != ':' || !EndsOrSpaceFollows(text, colon))
        {
            return false;
        }

        var value = SkipSpaces(text, colon + 1);
        if (value >= text.Length)
        {
            return false;
        }

        // A block scalar header such as "|" or ">-" is the scalar that the tokenizer of yamllint finds, and a flow
        // collection is searched for the first entry whose value is a scalar
        return text[value] switch
        {
            '|' or '>' => IsBlockScalarHeader(text, value),
            '[' or '{' => FlowValueIsNonBreakable(text, value),
            _ => IsScalarStart(text, value) && text.IndexOf(' ', value) < 0
        };
    }

    /// <summary>
    ///     Determines whether the rest of a line is a block scalar header: the indicator, then at most a chomping
    ///     indicator and an indentation indicator in either order, and nothing else.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The index of the <c>|</c> or <c>&gt;</c>.</param>
    /// <returns><see langword="true"/> when the header is valid and ends the line.</returns>
    private static bool IsBlockScalarHeader(string text, int index)
    {
        var chomping = false;
        var indentation = false;
        for (var i = index + 1; i < text.Length; i++)
        {
            var c = text[i];
            if (c is '+' or '-' && !chomping)
            {
                chomping = true;
            }
            else if (c is >= '1' and <= '9' && !indentation)
            {
                indentation = true;
            }
            else
            {
                // A space (a comment may follow), a repeated indicator, or any other character
                return false;
            }
        }

        return true;
    }

    /// <summary>
    ///     Finds, in a flow collection that ends the line, the first value indicator whose value is a scalar, and
    ///     checks that the rest of the line from that scalar has no space, as yamllint does when it reads the
    ///     tokens of the line.
    /// </summary>
    /// <remarks>
    ///     The scan follows the scanner of yamllint: a colon is a value indicator inside a flow collection wherever a
    ///     token starts, and outside one only when a space or the end of the line follows it, and a plain scalar ends at a
    ///     flow indicator only inside a flow collection. A question mark inside a flow collection is a key indicator.
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <param name="index">The index of the <c>[</c> or <c>{</c> that starts the collection.</param>
    /// <returns><see langword="true"/> when such a scalar is found and no space follows its start.</returns>
    private static bool FlowValueIsNonBreakable(string text, int index)
    {
        var i = index;
        var depth = 0;
        while (i < text.Length)
        {
            var c = text[i];
            if (c is '[' or '{')
            {
                depth++;
                i++;
            }
            else if (c is ']' or '}')
            {
                depth = Math.Max(0, depth - 1);
                i++;
            }
            else if (c is ' ' or ',' || (c == '?' && depth > 0))
            {
                // A question mark inside a flow collection is a key indicator, whatever follows it
                i++;
            }
            else if (c is '"' or '\'')
            {
                i = ScanQuoted(text, i);
                if (i < 0)
                {
                    return false;
                }
            }
            else if (c == ':' && (depth > 0 || EndsOrSpaceFollows(text, i)))
            {
                // A value indicator: the next token must be a scalar
                var next = SkipSpaces(text, i + 1);
                if (next >= text.Length)
                {
                    return false;
                }

                if (text[next] is '[' or ']' or '{' or '}' or ',' || (text[next] == '?' && depth > 0))
                {
                    i = next;
                    continue;
                }

                var isScalar = text[next] is '"' or '\'' ? ScanQuoted(text, next) >= 0 : IsScalarStart(text, next);
                return isScalar && text.IndexOf(' ', next) < 0;
            }
            else
            {
                i = ScanPlain(text, i, depth > 0);
            }
        }

        return false;
    }

    /// <summary>
    ///     Scans a plain scalar of the tokens that follow a key.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The index of the first character of the scalar.</param>
    /// <param name="inFlow">Whether the scalar is inside a flow collection.</param>
    /// <returns>
    ///     The index after the scalar, which ends at a colon followed by a space or the end (inside a flow collection
    ///     also by a flow indicator), at a flow indicator inside a flow collection, or at a comment, which ends the line.
    /// </returns>
    private static int ScanPlain(string text, int index, bool inFlow)
    {
        var i = index + 1;
        while (i < text.Length)
        {
            var c = text[i];
            if (inFlow && c is '[' or ']' or '{' or '}' or ',')
            {
                break;
            }

            if (c == ':' && (i + 1 >= text.Length || text[i + 1] == ' ' || (inFlow && text[i + 1] is '[' or ']' or '{' or '}' or ',')))
            {
                break;
            }

            if (c == ' ' && i + 1 < text.Length && text[i + 1] == '#')
            {
                // A comment ends the line for the purpose of the scan
                return text.Length;
            }

            i++;
        }

        return i;
    }
    /// <summary>
    ///     Skips spaces.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The index to start at.</param>
    /// <returns>The index of the first character that is not a space, or the length of the text.</returns>
    private static int SkipSpaces(string text, int index)
    {
        while (index < text.Length && text[index] == ' ')
        {
            index++;
        }

        return index;
    }

    /// <summary>
    ///     Skips sequence markers, which are a hyphen followed by a space or the end of the line.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The index to start at.</param>
    /// <returns>The index after the markers and the spaces that follow them.</returns>
    private static int SkipSequenceMarkers(string text, int index)
    {
        while (index < text.Length && text[index] == '-' && EndsOrSpaceFollows(text, index))
        {
            index = SkipSpaces(text, index + 1);
        }

        return index;
    }

    /// <summary>
    ///     Determines whether the character at an index is the last one or is followed by a space.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The index of the character.</param>
    /// <returns><see langword="true"/> when nothing follows or a space follows; otherwise <see langword="false"/>.</returns>
    private static bool EndsOrSpaceFollows(string text, int index) => index + 1 >= text.Length || text[index + 1] == ' ';

    /// <summary>
    ///     Determines whether a scalar can start at an index.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The index of the first character of the candidate scalar; must be inside the text.</param>
    /// <returns><see langword="true"/> when a quoted scalar is closed on the line or a plain scalar can start; otherwise <see langword="false"/>.</returns>
    private static bool IsScalarStart(string text, int index)
    {
        var c = text[index];
        if (c is '"' or '\'')
        {
            return ScanQuoted(text, index) >= 0;
        }

        // An indicator that starts a collection, an anchor, a tag, a comment, or a block scalar is not a scalar;
        // a hyphen, question mark, or colon followed by a space is an indicator too
        return !NonScalarStarts.Contains(c) && !(c is '-' or '?' or ':' && EndsOrSpaceFollows(text, index));
    }

    /// <summary>
    ///     Scans a key.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The index of the first character of the key; must be inside the text.</param>
    /// <returns>The index after a quoted key, the index of the colon that ends a plain key, or -1 when no key is found.</returns>
    private static int ScanKey(string text, int index)
    {
        var c = text[index];
        if (c is '"' or '\'')
        {
            return ScanQuoted(text, index);
        }

        return IsScalarStart(text, index) ? ScanPlainKey(text, index) : -1;
    }

    /// <summary>
    ///     Scans a plain key up to the colon that ends it.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The index of the first character of the key.</param>
    /// <returns>The index of the colon, or -1 when a comment starts or the line ends first.</returns>
    private static int ScanPlainKey(string text, int index)
    {
        for (var i = index; i < text.Length; i++)
        {
            if (text[i] == ':' && EndsOrSpaceFollows(text, i))
            {
                return i;
            }

            // A comment starts at a hash that follows a space
            if (text[i] == ' ' && i + 1 < text.Length && text[i + 1] == '#')
            {
                return -1;
            }
        }

        return -1;
    }

    /// <summary>
    ///     Scans a quoted scalar.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The index of the opening quote.</param>
    /// <returns>The index after the closing quote, or -1 when the scalar is not closed on the line.</returns>
    private static int ScanQuoted(string text, int index)
    {
        var quote = text[index];
        var i = index + 1;
        while (i < text.Length)
        {
            if (quote == '"' && text[i] == '\\')
            {
                // A backslash starts an escape sequence in a double-quoted scalar; an invalid escape means the
                // text is not a valid scalar, so it is not recognized
                var length = EscapeLength(text, i);
                if (length < 0)
                {
                    return -1;
                }

                i += length;
            }
            else if (text[i] == quote && quote == '\'' && i + 1 < text.Length && text[i + 1] == '\'')
            {
                // Two single quotes are one quote character in a single-quoted scalar
                i += 2;
            }
            else if (text[i] == quote)
            {
                return i + 1;
            }
            else
            {
                i++;
            }
        }

        return -1;
    }

    /// <summary>
    ///     Measures the escape sequence that starts at a backslash in a double-quoted scalar.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The index of the backslash.</param>
    /// <returns>
    ///     The length of the escape sequence, including the backslash, or -1 when the escape is not one that
    ///     YAML defines or is cut short by the end of the line.
    /// </returns>
    private static int EscapeLength(string text, int index)
    {
        if (index + 1 >= text.Length)
        {
            return -1;
        }

        // Single-character escapes, then the hexadecimal forms: \x with 2 digits, \u with 4, \U with 8
        var digits = text[index + 1] switch
        {
            '0' or 'a' or 'b' or 't' or '\t' or 'n' or 'v' or 'f' or 'r' or 'e' or ' ' or '"' or '/' or '\\' or 'N' or '_' or 'L' or 'P' => 0,
            'x' => 2,
            'u' => 4,
            'U' => 8,
            _ => -1
        };

        if (digits < 0)
        {
            return -1;
        }

        // The hexadecimal digits must all be present on the line
        if (index + 2 + digits > text.Length)
        {
            return -1;
        }

        for (var i = index + 2; i < index + 2 + digits; i++)
        {
            if (!Uri.IsHexDigit(text[i]))
            {
                return -1;
            }
        }

        return 2 + digits;
    }
}
