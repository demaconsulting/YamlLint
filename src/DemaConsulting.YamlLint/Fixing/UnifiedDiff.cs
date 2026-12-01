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

using System.Globalization;
using System.Text;

namespace DemaConsulting.YamlLint.Fixing;

/// <summary>
///     Creates the unified diff of two texts, which is what a dry run of the fixing shows instead of writing the
///     file.
/// </summary>
/// <remarks>
///     <para>
///         The diff compares the lines of the two texts, a line including its terminator, so that a change of
///         the line ending style shows as a changed line. It has three lines of context around each change and
///         merges changes that are close together, as <c>diff -u</c> does. A last line without a terminator is
///         followed by the line <c>\ No newline at end of file</c>. A text of very many changed lines is shown
///         as one block of removed lines and one of added lines, because the minimal diff of such a text would
///         take too long to compute.
///     </para>
///     <para>
///         The class is static, stateless, and safe for concurrent use.
///     </para>
/// </remarks>
internal static class UnifiedDiff
{
    /// <summary>
    ///     The number of unchanged lines that are shown around a change.
    /// </summary>
    private const int Context = 3;

    /// <summary>
    ///     The largest product of the numbers of changed lines for which the minimal diff is computed.
    /// </summary>
    private const long MaximumCells = 4_000_000;

    /// <summary>
    ///     Creates the diff of two texts.
    /// </summary>
    /// <param name="path">The path to show in the header of the diff. Must not be <see langword="null"/>.</param>
    /// <param name="original">The text before the change. Must not be <see langword="null"/>.</param>
    /// <param name="modified">The text after the change. Must not be <see langword="null"/>.</param>
    /// <returns>The diff with line feeds as line breaks; the empty string when the texts are equal.</returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>.</exception>
    public static string Create(string path, string original, string modified)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(original);
        ArgumentNullException.ThrowIfNull(modified);

        if (string.Equals(original, modified, StringComparison.Ordinal))
        {
            return string.Empty;
        }

        var script = Script(SplitLines(original), SplitLines(modified));
        var builder = new StringBuilder();
        builder.Append("--- a/").Append(path).Append('\n').Append("+++ b/").Append(path).Append('\n');
        AppendHunks(builder, script);
        return builder.ToString();
    }

    /// <summary>
    ///     Splits a text into lines, each with its terminator.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The lines; the last one has no terminator when the text does not end with a line feed.</returns>
    private static List<string> SplitLines(string text)
    {
        var lines = new List<string>();
        var start = 0;
        while (start < text.Length)
        {
            var feed = text.IndexOf('\n', start);
            var end = feed < 0 ? text.Length : feed + 1;
            lines.Add(text[start..end]);
            start = end;
        }

        return lines;
    }

    /// <summary>
    ///     Computes the lines that two texts have in common and the lines that differ.
    /// </summary>
    /// <param name="old">The lines of the original text.</param>
    /// <param name="updated">The lines of the modified text.</param>
    /// <returns>The edit script: every line of both texts once, as unchanged, removed, or added.</returns>
    private static List<(char Mark, string Line)> Script(List<string> old, List<string> updated)
    {
        var script = new List<(char Mark, string Line)>();

        // The common lines at both ends need no comparison
        var prefix = 0;
        while (prefix < old.Count && prefix < updated.Count && old[prefix] == updated[prefix])
        {
            prefix++;
        }

        var suffix = 0;
        while (suffix < old.Count - prefix && suffix < updated.Count - prefix
            && old[^(suffix + 1)] == updated[^(suffix + 1)])
        {
            suffix++;
        }

        for (var i = 0; i < prefix; i++)
        {
            script.Add((' ', old[i]));
        }

        var middleOld = old.GetRange(prefix, old.Count - prefix - suffix);
        var middleNew = updated.GetRange(prefix, updated.Count - prefix - suffix);
        AppendMiddle(script, middleOld, middleNew);

        for (var i = old.Count - suffix; i < old.Count; i++)
        {
            script.Add((' ', old[i]));
        }

        return script;
    }

    /// <summary>
    ///     Adds the edit script of the lines between the common start and the common end of two texts.
    /// </summary>
    /// <param name="script">The script that receives the lines.</param>
    /// <param name="old">The changed lines of the original text.</param>
    /// <param name="updated">The changed lines of the modified text.</param>
    private static void AppendMiddle(List<(char Mark, string Line)> script, List<string> old, List<string> updated)
    {
        // Past the limit the whole middle is one block, which is a correct if not minimal diff
        if ((long)old.Count * updated.Count > MaximumCells)
        {
            script.AddRange(old.Select(line => ('-', line)));
            script.AddRange(updated.Select(line => ('+', line)));
            return;
        }

        // Longest common subsequence of the lines, computed from the end so that the script reads forward
        var table = new int[old.Count + 1, updated.Count + 1];
        for (var i = old.Count - 1; i >= 0; i--)
        {
            for (var j = updated.Count - 1; j >= 0; j--)
            {
                table[i, j] = old[i] == updated[j]
                    ? table[i + 1, j + 1] + 1
                    : Math.Max(table[i + 1, j], table[i, j + 1]);
            }
        }

        int a = 0, b = 0;
        while (a < old.Count || b < updated.Count)
        {
            if (a < old.Count && b < updated.Count && old[a] == updated[b])
            {
                script.Add((' ', old[a]));
                a++;
                b++;
            }
            else if (a < old.Count && (b == updated.Count || table[a + 1, b] >= table[a, b + 1]))
            {
                script.Add(('-', old[a++]));
            }
            else
            {
                script.Add(('+', updated[b++]));
            }
        }
    }

    /// <summary>
    ///     Writes the hunks of an edit script.
    /// </summary>
    /// <param name="builder">The builder that receives the text.</param>
    /// <param name="script">The edit script.</param>
    private static void AppendHunks(StringBuilder builder, List<(char Mark, string Line)> script)
    {
        var changes = Enumerable.Range(0, script.Count).Where(i => script[i].Mark != ' ').ToList();
        var index = 0;
        while (index < changes.Count)
        {
            // A hunk covers the context before its first change and extends over changes that are close
            var first = Math.Max(0, changes[index] - Context);
            var last = changes[index];
            while (index + 1 < changes.Count && changes[index + 1] - last <= (2 * Context) + 1)
            {
                index++;
                last = changes[index];
            }

            index++;
            var end = Math.Min(script.Count - 1, last + Context);
            AppendHunk(builder, script, first, end);
        }
    }

    /// <summary>
    ///     Writes one hunk.
    /// </summary>
    /// <param name="builder">The builder that receives the text.</param>
    /// <param name="script">The edit script.</param>
    /// <param name="first">The index of the first line of the hunk in the script.</param>
    /// <param name="last">The index of the last line of the hunk in the script.</param>
    private static void AppendHunk(StringBuilder builder, List<(char Mark, string Line)> script, int first, int last)
    {
        // The line numbers of the first line of the hunk in both texts
        var oldStart = script.Take(first).Count(entry => entry.Mark != '+') + 1;
        var newStart = script.Take(first).Count(entry => entry.Mark != '-') + 1;
        var slice = script.GetRange(first, last - first + 1);
        var oldCount = slice.Count(entry => entry.Mark != '+');
        var newCount = slice.Count(entry => entry.Mark != '-');

        // A hunk with no lines in one text starts one line earlier, as diff -u writes it
        builder.Append(CultureInfo.InvariantCulture, $"@@ -{(oldCount == 0 ? oldStart - 1 : oldStart)},{oldCount} +{(newCount == 0 ? newStart - 1 : newStart)},{newCount} @@\n");
        foreach (var (mark, line) in slice)
        {
            builder.Append(mark).Append(line);
            if (!line.EndsWith('\n'))
            {
                builder.Append('\n').Append("\\ No newline at end of file\n");
            }
        }
    }
}
