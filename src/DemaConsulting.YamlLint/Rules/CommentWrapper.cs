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
///         The comment keeps its indentation and its number signs (the prefix of its lines), a paragraph ends at a
///         line that is not a comment of the same prefix, at a bare number sign, at a list item, or at text that
///         looks like a directive or like commented-out YAML. Those lines and any line with a URL are left alone,
///         because wrapping them would change their meaning or make them useless. The words of the long line are
///         filled into lines of at most the maximum length; what does not fit moves to the front of the next line of
///         the paragraph, which is filled again, and so on until a line is short enough, so that only the lines of
///         the paragraph that need to change change. A word that is longer than a line stays whole on a line of its
///         own. Runs of spaces in a changed line become single spaces.
///     </para>
///     <para>
///         The class is static, stateless, and safe for concurrent use.
///     </para>
/// </remarks>
internal static class CommentWrapper
{
    /// <summary>
    ///     Plans the re-wrap of a comment line that is too long.
    /// </summary>
    /// <param name="document">The document. Must not be <see langword="null"/>.</param>
    /// <param name="ownLineComments">The comments that stand on a line of their own, by line number. Must not be <see langword="null"/>.</param>
    /// <param name="line">The line that is too long. Must not be <see langword="null"/>.</param>
    /// <param name="max">The longest allowed line, in code points.</param>
    /// <param name="newLine">The line terminator to write between lines that the wrap adds. Must not be <see langword="null"/>.</param>
    /// <returns>The edit that replaces the lines of the paragraph that change, or <see langword="null"/> when the comment is left alone.</returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>.</exception>
    public static TextEdit? Plan(
        SourceDocument document,
        IReadOnlyDictionary<int, SourceComment> ownLineComments,
        SourceLine line,
        int max,
        string newLine)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(ownLineComments);
        ArgumentNullException.ThrowIfNull(line);
        ArgumentNullException.ThrowIfNull(newLine);

        var prefix = PrefixOf(line.Text);
        if (!IsWrappable(line, prefix))
        {
            return null;
        }

        // Fill the words of the line; what does not fit goes to the front of the next line of the paragraph
        var words = WordsOf(line.Text[prefix.Length..]);
        var result = new List<string>();
        var last = line;
        while (true)
        {
            var filled = Fill(words, prefix, max);
            if (filled.Count == 1)
            {
                result.Add(string.Join(' ', filled[0]).Insert(0, prefix));
                break;
            }

            result.AddRange(filled.Take(filled.Count - 1).Select(piece => prefix + string.Join(' ', piece)));
            var tail = filled[^1];
            var next = last.Number < document.Lines.Count ? document.Lines[last.Number] : null;
            if (next is not null && ownLineComments.ContainsKey(next.Number) && IsContinuation(next, prefix))
            {
                words = [.. tail, .. WordsOf(next.Text[prefix.Length..])];
                last = next;
                continue;
            }

            result.Add(prefix + string.Join(' ', tail));
            break;
        }

        var start = line.StartIndex;
        var end = last.StartIndex + last.Text.Length;
        var replacement = string.Join(newLine, result);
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
    ///     Determines whether a comment line is prose that may be wrapped.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="prefix">The prefix of the line; empty when the line has no usable prefix.</param>
    /// <returns><see langword="true"/> when the line may be wrapped.</returns>
    private static bool IsWrappable(SourceLine line, string prefix) =>
        prefix.Length > 0
        && prefix.Length < line.Text.Length
        && !(line.Number == 1 && line.Text.StartsWith("#!", StringComparison.Ordinal))
        && IsProse(line.Text[prefix.Length..]);

    /// <summary>
    ///     Determines whether a line continues the paragraph of a comment.
    /// </summary>
    /// <param name="line">The line after the comment.</param>
    /// <param name="prefix">The prefix of the comment.</param>
    /// <returns><see langword="true"/> when the line has the same prefix and text that may be wrapped.</returns>
    private static bool IsContinuation(SourceLine line, string prefix) =>
        line.Text.StartsWith(prefix, StringComparison.Ordinal)
        && line.Text.Length > prefix.Length
        && line.Text[prefix.Length] is not (' ' or '\t')
        && IsProse(line.Text[prefix.Length..]);

    /// <summary>
    ///     Determines whether the text of a comment is prose, as opposed to a directive, a list item, a URL, or
    ///     commented-out YAML.
    /// </summary>
    /// <param name="body">The text after the prefix.</param>
    /// <returns><see langword="true"/> when the text may be wrapped.</returns>
    private static bool IsProse(string body)
    {
        if (body.Length == 0 || body.Contains("://", StringComparison.Ordinal))
        {
            return false;
        }

        // yamllint directives are read by their exact text
        if (body.StartsWith("yamllint ", StringComparison.Ordinal) || body == "yamllint")
        {
            return false;
        }

        // A list item, in the markers of Markdown and of YAML
        if (IsListItem(body))
        {
            return false;
        }

        // Commented-out YAML: a flow collection, or a key with a value that is a single word
        if (body[0] is '{' or '[')
        {
            return false;
        }

        var space = body.IndexOf(' ', StringComparison.Ordinal);
        var firstWord = space < 0 ? body : body[..space];
        if (firstWord.Length > 1 && firstWord[^1] == ':' && firstWord[..^1].All(IsKeyCharacter))
        {
            var rest = space < 0 ? string.Empty : body[(space + 1)..].Trim();
            return rest.Length > 0 && rest.Contains(' ', StringComparison.Ordinal) && rest[0] is not ('"' or '\'' or '[' or '{');
        }

        return true;
    }

    /// <summary>
    ///     Determines whether a character may be part of a YAML key that is not prose.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> for letters, digits, and the characters <c>_ . - /</c>.</returns>
    private static bool IsKeyCharacter(char character) =>
        char.IsLetterOrDigit(character) || character is '_' or '.' or '-' or '/';

    /// <summary>
    ///     Determines whether the text starts with a list marker.
    /// </summary>
    /// <param name="body">The text of the comment.</param>
    /// <returns><see langword="true"/> for <c>- </c>, <c>* </c>, <c>+ </c>, and <c>1. </c> or <c>1) </c> with any number.</returns>
    private static bool IsListItem(string body)
    {
        if (body[0] is '-' or '*' or '+')
        {
            return body.Length == 1 || body[1] == ' ';
        }

        var digits = 0;
        while (digits < body.Length && char.IsAsciiDigit(body[digits]))
        {
            digits++;
        }

        return digits > 0 && digits + 1 < body.Length && body[digits] is '.' or ')' && body[digits + 1] == ' ';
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
    /// <param name="prefix">The prefix of every line.</param>
    /// <param name="max">The longest allowed line, in code points.</param>
    /// <returns>The words of each line; a word that is longer than a line has a line of its own.</returns>
    private static List<List<string>> Fill(List<string> words, string prefix, int max)
    {
        var lines = new List<List<string>>();
        var current = new List<string>();
        var width = GreedyBreaker.CodePoints(prefix, 0, prefix.Length);
        foreach (var word in words)
        {
            var wordWidth = GreedyBreaker.CodePoints(word, 0, word.Length);
            if (current.Count > 0 && width + 1 + wordWidth > max)
            {
                lines.Add(current);
                current = [];
                width = GreedyBreaker.CodePoints(prefix, 0, prefix.Length);
            }

            width += (current.Count > 0 ? 1 : 0) + wordWidth;
            current.Add(word);
        }

        lines.Add(current);
        return lines;
    }
}
