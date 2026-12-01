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

namespace DemaConsulting.YamlLint.FileSelection;

/// <summary>
///     One compiled line of an ignore pattern file: its segments, whether it negates, and whether it
///     applies to directories only.
/// </summary>
/// <remarks>
///     The line grammar is the one of gitignore. Blank lines and lines that start with <c>#</c> are not
///     patterns. A leading <c>!</c> negates the pattern. A trailing <c>/</c> restricts the pattern to
///     directories. A pattern that has a <c>/</c> at its start or in its middle is anchored to the root;
///     one without is matched at any depth, which is compiled by prepending the recursive wildcard.
///     Trailing spaces are removed unless escaped with a backslash, and a backslash makes the next character
///     ordinary (so <c>\#</c> and <c>\!</c> start a pattern with those characters). A pattern matches a path
///     when it matches the path itself or one of its parent directories, so a pattern for a directory covers
///     everything below it. Instances are immutable and safe for concurrent use.
/// </remarks>
internal sealed class IgnorePattern
{
    /// <summary>
    ///     The compiled segments of the pattern.
    /// </summary>
    private readonly GlobSegment[] _segments;

    /// <summary>
    ///     Initializes a new instance of the <see cref="IgnorePattern"/> class.
    /// </summary>
    /// <param name="text">The text of the pattern line after trailing spaces were removed.</param>
    /// <param name="segments">The compiled segments.</param>
    /// <param name="negated">Whether the pattern negates.</param>
    /// <param name="directoryOnly">Whether the pattern applies to directories only.</param>
    private IgnorePattern(string text, GlobSegment[] segments, bool negated, bool directoryOnly)
    {
        Text = text;
        _segments = segments;
        Negated = negated;
        DirectoryOnly = directoryOnly;
    }

    /// <summary>
    ///     Gets the text of the pattern line, without trailing spaces that were not escaped.
    /// </summary>
    public string Text { get; }

    /// <summary>
    ///     Gets a value indicating whether the pattern negates: a path that it matches is not ignored.
    /// </summary>
    public bool Negated { get; }

    /// <summary>
    ///     Gets a value indicating whether the pattern applies to directories only (it ended with <c>/</c>).
    /// </summary>
    public bool DirectoryOnly { get; }

    /// <summary>
    ///     Compiles one line of an ignore pattern file.
    /// </summary>
    /// <param name="line">The line, without its line terminator. Must not be <see langword="null"/>.</param>
    /// <returns>The compiled pattern, or <see langword="null"/> for a blank line, a comment, or a line that has no effect.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="line"/> is <see langword="null"/>.</exception>
    public static IgnorePattern? Parse(string line)
    {
        ArgumentNullException.ThrowIfNull(line);

        // Blank lines and comments are not patterns; an escaped first character is handled below
        var text = TrimTrailingSpaces(line.TrimEnd('\r'));
        if (text.Length == 0 || text[0] == '#')
        {
            return null;
        }

        var negated = text[0] == '!';
        var body = negated ? text[1..] : text;

        // A trailing slash restricts the pattern to directories
        var directoryOnly = body.Length > 0 && body[^1] == '/' && !IsEscaped(body, body.Length - 1);
        if (directoryOnly)
        {
            body = body[..^1];
        }

        // A slash at the start or in the middle anchors the pattern to the root; otherwise it matches at any depth
        var anchored = body.Contains('/');
        var segments = SplitSegments(body);
        if (segments.Count == 0)
        {
            return null;
        }

        if (!anchored)
        {
            segments.Insert(0, GlobSegment.Globstar);
        }

        return new IgnorePattern(text, [.. CollapseRecursiveWildcards(segments)], negated, directoryOnly);
    }

    /// <summary>
    ///     Determines whether the pattern matches a path, either the path itself or one of its parent
    ///     directories.
    /// </summary>
    /// <param name="segments">The segments of the path, without separators. Must not be <see langword="null"/>.</param>
    /// <param name="isDirectory">Whether the path itself is a directory; its parents always are.</param>
    /// <returns><see langword="true"/> when the pattern matches; otherwise <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="segments"/> is <see langword="null"/>.</exception>
    public bool Matches(IReadOnlyList<string> segments, bool isDirectory)
    {
        ArgumentNullException.ThrowIfNull(segments);
        for (var length = 1; length <= segments.Count; length++)
        {
            // A directory-only pattern cannot match the path itself when it is a file
            if (length == segments.Count && DirectoryOnly && !isDirectory)
            {
                continue;
            }

            if (MatchFrom(0, segments, 0, length))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    ///     Removes trailing spaces that are not escaped with a backslash.
    /// </summary>
    /// <param name="line">The line to trim.</param>
    /// <returns>The line without its unescaped trailing spaces.</returns>
    private static string TrimTrailingSpaces(string line)
    {
        var end = line.Length;
        while (end > 0 && line[end - 1] == ' ' && !IsEscaped(line, end - 1))
        {
            end--;
        }

        return line[..end];
    }

    /// <summary>
    ///     Determines whether the character at an index is escaped by an odd number of backslashes.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The index of the character.</param>
    /// <returns><see langword="true"/> when the character is escaped; otherwise <see langword="false"/>.</returns>
    private static bool IsEscaped(string text, int index)
    {
        var backslashes = 0;
        while (index - 1 - backslashes >= 0 && text[index - 1 - backslashes] == '\\')
        {
            backslashes++;
        }

        return backslashes % 2 == 1;
    }

    /// <summary>
    ///     Splits a pattern body at the separators that are not escaped and compiles each segment, skipping
    ///     empty segments.
    /// </summary>
    /// <param name="body">The pattern body.</param>
    /// <returns>The compiled segments.</returns>
    private static List<GlobSegment> SplitSegments(string body)
    {
        var segments = new List<GlobSegment>();
        var start = 0;
        for (var i = 0; i <= body.Length; i++)
        {
            // An escaped slash is not a separator; it stays in its segment and can never match
            if (i < body.Length && (body[i] != '/' || IsEscaped(body, i)))
            {
                continue;
            }

            if (i > start)
            {
                segments.Add(GlobSegment.Compile(body[start..i]));
            }

            start = i + 1;
        }

        return segments;
    }

    /// <summary>
    ///     Replaces each run of consecutive recursive wildcards by one.
    /// </summary>
    /// <param name="segments">The segments.</param>
    /// <returns>The segments without consecutive recursive wildcards.</returns>
    private static IEnumerable<GlobSegment> CollapseRecursiveWildcards(List<GlobSegment> segments)
    {
        for (var i = 0; i < segments.Count; i++)
        {
            if (!(segments[i].IsGlobstar && i > 0 && segments[i - 1].IsGlobstar))
            {
                yield return segments[i];
            }
        }
    }

    /// <summary>
    ///     Matches the pattern segments from an index against the first path segments.
    /// </summary>
    /// <param name="patternIndex">The index of the next pattern segment.</param>
    /// <param name="path">The segments of the path.</param>
    /// <param name="pathIndex">The index of the next path segment.</param>
    /// <param name="pathEnd">The index after the last path segment that may be used.</param>
    /// <returns><see langword="true"/> when the rest of the pattern matches exactly the rest of the used path.</returns>
    private bool MatchFrom(int patternIndex, IReadOnlyList<string> path, int pathIndex, int pathEnd)
    {
        if (patternIndex == _segments.Length)
        {
            return pathIndex == pathEnd;
        }

        var segment = _segments[patternIndex];
        if (!segment.IsGlobstar)
        {
            return pathIndex < pathEnd
                && segment.Matches(path[pathIndex])
                && MatchFrom(patternIndex + 1, path, pathIndex + 1, pathEnd);
        }

        // A recursive wildcard matches any number of segments; at the end of a pattern it must match at
        // least one, so that "abc/**" matches what is inside "abc" but not "abc" itself
        var minimum = patternIndex == _segments.Length - 1 ? 1 : 0;
        for (var count = minimum; pathIndex + count <= pathEnd; count++)
        {
            if (MatchFrom(patternIndex + 1, path, pathIndex + count, pathEnd))
            {
                return true;
            }
        }

        return false;
    }
}
