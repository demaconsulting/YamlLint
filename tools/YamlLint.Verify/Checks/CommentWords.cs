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

using YamlDotNet.Core;
using YamlDotNet.Core.Tokens;

namespace DemaConsulting.YamlLint.Verify.Checks;

/// <summary>
///     Extracts the words of the comments of a YAML text, to check that a fix kept the comments.
/// </summary>
/// <remarks>
///     <para>
///         The comments are read with the YamlDotNet scanner. Each comment is split at white space and the
///         leading number signs of each word are dropped, so re-wrapping a comment over more lines, adding the space
///         after <c>#</c> and moving a comment together with its key all keep the same words. The result is the
///         sorted list of all words, which is compared as a multiset.
///     </para>
///     <para>
///         A text that the scanner cannot read has no comment words (<see langword="null"/>). Pure and thread-safe.
///     </para>
/// </remarks>
internal static class CommentWords
{
    /// <summary>
    ///     Reads the comment words of a text.
    /// </summary>
    /// <param name="text">The YAML text. Must not be null.</param>
    /// <returns>The sorted words, or <see langword="null"/> when the scanner fails on the text.</returns>
    public static IReadOnlyList<string>? Of(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var words = new List<string>();
        try
        {
            using var reader = new StringReader(text);
            var scanner = new Scanner(reader, skipComments: false);
            while (scanner.MoveNext())
            {
                if (scanner.Current is Comment comment)
                {
                    words.AddRange(Split(comment.Value));
                }
            }
        }
        catch (YamlException)
        {
            return null;
        }

        words.Sort(StringComparer.Ordinal);
        return words;
    }

    /// <summary>
    ///     Splits the text of a comment into words.
    /// </summary>
    /// <param name="comment">The text of the comment. Must not be null.</param>
    /// <returns>The words without their leading number signs; words that are only number signs are dropped.</returns>
    public static IEnumerable<string> Split(string comment)
    {
        ArgumentNullException.ThrowIfNull(comment);
        return comment
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(static word => word.TrimStart('#'))
            .Where(static word => word.Length > 0);
    }

    /// <summary>
    ///     Describes how two sorted word lists differ.
    /// </summary>
    /// <param name="before">The words before the fix. Must not be null.</param>
    /// <param name="after">The words after the fix. Must not be null.</param>
    /// <returns><see langword="null"/> when the lists are equal; otherwise the words that were lost and the words that were added.</returns>
    public static string? Difference(IReadOnlyList<string> before, IReadOnlyList<string> after)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        if (before.SequenceEqual(after, StringComparer.Ordinal))
        {
            return null;
        }

        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var word in before)
        {
            counts[word] = counts.GetValueOrDefault(word) + 1;
        }

        foreach (var word in after)
        {
            counts[word] = counts.GetValueOrDefault(word) - 1;
        }

        var lost = counts.Where(static p => p.Value > 0).Select(static p => p.Value > 1 ? $"{p.Key} x{p.Value}" : p.Key).Take(8).ToList();
        var added = counts.Where(static p => p.Value < 0).Select(static p => p.Value < -1 ? $"{p.Key} x{-p.Value}" : p.Key).Take(8).ToList();
        return $"lost [{string.Join(", ", lost)}] added [{string.Join(", ", added)}]";
    }
}
