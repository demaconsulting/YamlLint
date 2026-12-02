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
///     Re-wraps a comment that is too long: the words move to the next line of the comment, and flow on into the
///     lines that follow in the same paragraph.
/// </summary>
/// <remarks>
///     <para>
///         The comment keeps its indentation and its number signs (the prefix of its lines). A comment is one of
///         three shapes. Prose is wrapped like a paragraph: a paragraph ends at a line that is not a comment of the
///         same prefix, at a bare number sign, at a list item, or at text that looks like commented-out YAML. A
///         list item (<c>- </c>, <c>* </c>, <c>+ </c>, <c>1. </c>, <c>1) </c>) is wrapped with a hanging indent
///         under its text, and its own continuation lines are re-filled with it. Commented-out YAML (a key with a
///         quoted or flow value, or a flow collection) is broken at its spaces with a hanging indent of two spaces,
///         so that it is still valid YAML when the comment is removed, and its neighbors are left alone. A URL is a
///         word like any other and is never broken. Lines that look like a <c>yamllint</c> directive, a shebang, or
///         a bare number sign are never changed. The words of the long line are filled into lines of at most the
///         maximum length; what does not fit moves to the front of the next line of the paragraph, which is filled
///         again, and so on until a line is short enough, so that only the lines of the paragraph that need to
///         change change. A word that is longer than a line stays whole on a line of its own, and when the rule
///         accepts such a line only when it has no spaces after the number signs, the spaces that indent the word
///         are dropped. Runs of spaces in a changed line become single spaces. A decorative border such as
///         <c>#     ...     #</c> that is too wide gives up the spaces inside it.
///     </para>
///     <para>
///         The class is static, stateless, and safe for concurrent use.
///     </para>
/// </remarks>
internal static class CommentWrapper
{
    /// <summary>
    ///     The hanging indent of the continuation lines of commented-out YAML.
    /// </summary>
    private const int CodeIndent = 2;

    /// <summary>
    ///     A placeholder in the text of a planned line for a line break that the wrap adds inside the line; it
    ///     cannot occur in a comment.
    /// </summary>
    private const string LineBreakMark = "\0";

    /// <summary>
    ///     Plans the re-wrap of a comment line that is too long.
    /// </summary>
    /// <param name="document">The document. Must not be <see langword="null"/>.</param>
    /// <param name="ownLineComments">The comments that stand on a line of their own, by line number. Must not be <see langword="null"/>.</param>
    /// <param name="line">The line that is too long. Must not be <see langword="null"/>.</param>
    /// <param name="max">The longest allowed line, in code points.</param>
    /// <param name="newLine">The line terminator to write between lines that the wrap adds. Must not be <see langword="null"/>.</param>
    /// <param name="isAccepted">Tells whether the rule accepts a line of the given text although it is too long. Must not be <see langword="null"/>.</param>
    /// <returns>The edit that replaces the lines of the paragraph that change, or <see langword="null"/> when the comment is left alone.</returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>.</exception>
    public static TextEdit? Plan(
        SourceDocument document,
        IReadOnlyDictionary<int, SourceComment> ownLineComments,
        SourceLine line,
        int max,
        string newLine,
        Func<string, bool> isAccepted)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(ownLineComments);
        ArgumentNullException.ThrowIfNull(line);
        ArgumentNullException.ThrowIfNull(newLine);
        ArgumentNullException.ThrowIfNull(isAccepted);

        var prefix = PrefixOf(line.Text);
        if (!IsWrappable(line, prefix))
        {
            return null;
        }

        var body = line.Text[prefix.Length..];
        if (IsBorder(body))
        {
            return PlanBorder(line, prefix, body, max);
        }

        // Fill the words of the line; what does not fit goes to the front of the next line of the paragraph
        var shape = ShapeOf(prefix, body);
        var words = WordsOf(body[shape.TextStart..]);
        var result = new List<string>();
        var last = line;
        var atStart = true;
        while (true)
        {
            var filled = Fill(words, atStart ? shape.First : shape.Rest, shape.Rest, max);
            for (var i = 0; i < filled.Count - 1; i++)
            {
                result.Add(Emit(atStart && i == 0 ? shape.First : shape.Rest, filled[i], shape, max, isAccepted, atStart && i == 0));
            }

            var tail = filled[^1];
            var firstOfTail = atStart && filled.Count == 1;
            var next = last.Number < document.Lines.Count ? document.Lines[last.Number] : null;
            if (filled.Count > 1 && shape.CanMerge && next is not null && ownLineComments.ContainsKey(next.Number) && IsContinuation(next, shape.Rest))
            {
                words = [.. tail, .. WordsOf(next.Text[shape.Rest.Length..])];
                last = next;
                atStart = false;
                continue;
            }

            result.Add(Emit(firstOfTail ? shape.First : shape.Rest, tail, shape, max, isAccepted, firstOfTail));
            break;
        }

        var start = line.StartIndex;
        var end = last.StartIndex + last.Text.Length;
        var replacement = string.Join(newLine, result).Replace(LineBreakMark, newLine, StringComparison.Ordinal);
        return string.Equals(document.Text[start..end], replacement, StringComparison.Ordinal)
            ? null
            : TextEdit.Replace(start, end, replacement);
    }

    /// <summary>
    ///     Gets the part of a comment line that every line of its paragraph starts with: the indentation, the
    ///     number signs, and the spaces after them.
    /// </summary>
    /// <param name="text">The text of the line.</param>
    /// <returns>The prefix.</returns>
    private static string PrefixOf(string text)
    {
        var index = 0;
        while (index < text.Length && text[index] is ' ' or '\t')
        {
            index++;
        }

        while (index < text.Length && text[index] == '#')
        {
            index++;
        }

        var hashesEnd = index;
        while (index < text.Length && text[index] == ' ')
        {
            index++;
        }

        // Without a space after the number signs there is no way to write the continuation lines like the first
        return index == hashesEnd ? string.Empty : text[..index];
    }

    /// <summary>
    ///     Gets the indentation and the number signs of a prefix, followed by one space.
    /// </summary>
    /// <param name="prefix">The prefix of a comment line.</param>
    /// <returns>The prefix without the spaces after the number signs, plus one space.</returns>
    private static string Collapsed(string prefix) => prefix.TrimEnd(' ') + " ";

    /// <summary>
    ///     Determines whether a comment line is text that may be wrapped.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="prefix">The prefix of the line; empty when the line has no usable prefix.</param>
    /// <returns><see langword="true"/> when the line may be wrapped.</returns>
    private static bool IsWrappable(SourceLine line, string prefix) =>
        prefix.Length > 0
        && prefix.Length < line.Text.Length
        && !(line.Number == 1 && line.Text.StartsWith("#!", StringComparison.Ordinal))
        && !IsDirective(line.Text[prefix.Length..]);

    /// <summary>
    ///     Determines whether the text of a comment is a <c>yamllint</c> directive, whose exact text is read by the linter.
    /// </summary>
    /// <param name="body">The text after the prefix.</param>
    /// <returns><see langword="true"/> for a directive.</returns>
    private static bool IsDirective(string body) =>
        body.StartsWith("yamllint ", StringComparison.Ordinal) || body == "yamllint";

    /// <summary>
    ///     Determines whether the text of a comment is a decorative border: only number signs.
    /// </summary>
    /// <param name="body">The text after the prefix.</param>
    /// <returns><see langword="true"/> when the text is made of number signs.</returns>
    private static bool IsBorder(string body) => body.Length > 0 && body.All(character => character == '#');

    /// <summary>
    ///     Plans the narrowing of a border that is too wide, such as the right edge of a box that is drawn with number signs.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="prefix">The prefix of the line.</param>
    /// <param name="body">The border.</param>
    /// <param name="max">The longest allowed line, in code points.</param>
    /// <returns>The edit, or <see langword="null"/> when the line cannot be made to fit.</returns>
    private static TextEdit? PlanBorder(SourceLine line, string prefix, string body, int max)
    {
        // The spaces between the number signs on the left and the border give way, but one has to stay
        var lead = prefix.TrimEnd(' ');
        var room = max - GreedyBreaker.CodePoints(lead, 0, lead.Length) - body.Length;
        return room < 1
            ? null
            : TextEdit.Replace(line.StartIndex, line.StartIndex + line.Text.Length, lead + new string(' ', room) + body);
    }

    /// <summary>
    ///     Finds out how a comment is wrapped.
    /// </summary>
    /// <param name="prefix">The prefix of the line.</param>
    /// <param name="body">The text after the prefix.</param>
    /// <returns>The prefixes of the lines and where the words start.</returns>
    private static Shape ShapeOf(string prefix, string body)
    {
        var marker = ListMarkerLength(body);
        if (marker > 0)
        {
            return new Shape(prefix + body[..marker], prefix + new string(' ', marker), marker, CanMerge: true);
        }

        if (IsCode(body))
        {
            return new Shape(prefix, prefix + new string(' ', CodeIndent), 0, CanMerge: false);
        }

        return new Shape(prefix, prefix, 0, CanMerge: true);
    }

    /// <summary>
    ///     Determines whether a line continues the paragraph of a comment.
    /// </summary>
    /// <param name="line">The line after the comment.</param>
    /// <param name="restPrefix">The prefix of the continuation lines of the comment.</param>
    /// <returns><see langword="true"/> when the line has the same prefix and is text that may be wrapped as prose.</returns>
    private static bool IsContinuation(SourceLine line, string restPrefix) =>
        line.Text.StartsWith(restPrefix, StringComparison.Ordinal)
        && line.Text.Length > restPrefix.Length
        && line.Text[restPrefix.Length] is not (' ' or '\t')
        && IsProse(line.Text[restPrefix.Length..]);

    /// <summary>
    ///     Determines whether the text of a comment is prose, as opposed to a directive, a list item, a border, or
    ///     commented-out YAML.
    /// </summary>
    /// <param name="body">The text after the prefix.</param>
    /// <returns><see langword="true"/> when the text may be merged into a paragraph.</returns>
    private static bool IsProse(string body) =>
        body.Length > 0 && !IsDirective(body) && !IsBorder(body) && ListMarkerLength(body) == 0 && !IsCode(body);

    /// <summary>
    ///     Determines whether the text of a comment looks like commented-out YAML: a flow collection, or a key
    ///     with a value that is not several plain words.
    /// </summary>
    /// <param name="body">The text after the prefix.</param>
    /// <returns><see langword="true"/> for commented-out YAML.</returns>
    private static bool IsCode(string body)
    {
        if (body.Length == 0)
        {
            return false;
        }

        if (body[0] is '{' or '[')
        {
            return true;
        }

        var space = body.IndexOf(' ', StringComparison.Ordinal);
        var firstWord = space < 0 ? body : body[..space];
        if (firstWord.Length > 1 && firstWord[^1] == ':' && firstWord[..^1].All(IsKeyCharacter))
        {
            var rest = space < 0 ? string.Empty : body[(space + 1)..].Trim();
            return !(rest.Length > 0 && rest.Contains(' ', StringComparison.Ordinal) && rest[0] is not ('"' or '\'' or '[' or '{'));
        }

        return false;
    }

    /// <summary>
    ///     Determines whether a character may be part of a YAML key that is not prose.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> for letters, digits, and the characters <c>_ . - /</c>.</returns>
    private static bool IsKeyCharacter(char character) =>
        char.IsLetterOrDigit(character) || character is '_' or '.' or '-' or '/';

    /// <summary>
    ///     Measures the list marker that starts a text, with the spaces after it.
    /// </summary>
    /// <param name="body">The text of the comment.</param>
    /// <returns>
    ///     The length of <c>- </c>, <c>* </c>, <c>+ </c>, or a number with <c>.</c> or <c>)</c>, and the spaces that
    ///     follow; 0 when the text does not start with a marker or has nothing after it.
    /// </returns>
    private static int ListMarkerLength(string body)
    {
        var length = 0;
        if (body[0] is '-' or '*' or '+')
        {
            length = 1;
        }
        else
        {
            var digits = 0;
            while (digits < body.Length && char.IsAsciiDigit(body[digits]))
            {
                digits++;
            }

            if (digits > 0 && digits < body.Length && body[digits] is '.' or ')')
            {
                length = digits + 1;
            }
        }

        if (length == 0 || length >= body.Length || body[length] != ' ')
        {
            return 0;
        }

        var end = length;
        while (end < body.Length && body[end] == ' ')
        {
            end++;
        }

        return end < body.Length ? length + 1 : 0;
    }

    /// <summary>
    ///     Splits a text into words.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The words, without the white space between them.</returns>
    private static List<string> WordsOf(string text) =>
        [.. text.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries)];

    /// <summary>
    ///     Fills words into lines of at most a given width.
    /// </summary>
    /// <param name="words">The words.</param>
    /// <param name="firstPrefix">The prefix of the first line.</param>
    /// <param name="restPrefix">The prefix of the other lines.</param>
    /// <param name="max">The longest allowed line, in code points.</param>
    /// <returns>The words of each line; a word that is longer than a line has a line of its own.</returns>
    private static List<List<string>> Fill(List<string> words, string firstPrefix, string restPrefix, int max)
    {
        var lines = new List<List<string>>();
        var current = new List<string>();
        var width = GreedyBreaker.CodePoints(firstPrefix, 0, firstPrefix.Length);
        var restWidth = GreedyBreaker.CodePoints(restPrefix, 0, restPrefix.Length);
        foreach (var word in words)
        {
            var wordWidth = GreedyBreaker.CodePoints(word, 0, word.Length);
            if (current.Count > 0 && width + 1 + wordWidth > max)
            {
                lines.Add(current);
                current = [];
                width = restWidth;
            }

            width += (current.Count > 0 ? 1 : 0) + wordWidth;
            current.Add(word);
        }

        lines.Add(current);
        return lines;
    }

    /// <summary>
    ///     Writes one line of the comment.
    /// </summary>
    /// <param name="prefix">The prefix of the line.</param>
    /// <param name="words">The words of the line.</param>
    /// <param name="shape">The shape of the comment.</param>
    /// <param name="max">The longest allowed line, in code points.</param>
    /// <param name="isAccepted">Tells whether the rule accepts a line of the given text although it is too long.</param>
    /// <param name="isFirst">Whether the line is the first line of the comment, which starts with the list marker, if any.</param>
    /// <returns>The text of the line.</returns>
    private static string Emit(string prefix, List<string> words, Shape shape, int max, Func<string, bool> isAccepted, bool isFirst)
    {
        var text = prefix + string.Join(' ', words);

        // A word that is too long for a line is accepted by the rule when nothing but the word follows the
        // number signs, so the spaces that indent it (and the list marker's room) are given up
        if (words.Count == 1 && GreedyBreaker.CodePoints(text, 0, text.Length) > max)
        {
            if (isFirst && shape.TextStart > 0)
            {
                // A list item that is one long word: the marker stays on its line, and the word goes to a line of its own
                var wordLine = Collapsed(shape.Rest) + words[0];
                return GreedyBreaker.CodePoints(wordLine, 0, wordLine.Length) <= max || isAccepted(wordLine)
                    ? prefix.TrimEnd() + LineBreakMark + wordLine
                    : text;
            }

            var collapsed = Collapsed(prefix) + words[0];
            if (collapsed.Length < text.Length && (GreedyBreaker.CodePoints(collapsed, 0, collapsed.Length) <= max || isAccepted(collapsed)))
            {
                return collapsed;
            }
        }

        return text;
    }

    /// <summary>
    ///     How a comment is wrapped.
    /// </summary>
    /// <param name="First">The prefix of the first line, with the list marker if there is one.</param>
    /// <param name="Rest">The prefix of the continuation lines.</param>
    /// <param name="TextStart">The index in the text after the prefix where the words start.</param>
    /// <param name="CanMerge">Whether the following lines of the paragraph are re-filled with the words that move.</param>
    private readonly record struct Shape(string First, string Rest, int TextStart, bool CanMerge);
}
