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
///     An ordered set of ignore patterns with gitignore syntax, used to decide which paths are ignored.
/// </summary>
/// <remarks>
///     <para>
///         The pattern syntax is the one of gitignore: blank lines and <c>#</c> comments are skipped; a
///         leading <c>!</c> negates a pattern; a trailing <c>/</c> restricts a pattern to directories; a
///         pattern with a <c>/</c> at its start or in its middle is anchored to the root while one without
///         is matched at any depth; <c>*</c> and <c>?</c> never cross a <c>/</c>; <c>**</c> as a whole
///         segment matches any number of directories (and at the end of a pattern, everything inside); a
///         backslash makes the next character ordinary; trailing spaces are removed unless escaped.
///     </para>
///     <para>
///         A path is tested against all patterns in order and the last pattern that matches decides, as
///         the yamllint documentation describes: a path is ignored when its deciding pattern is not a
///         negation. A pattern matches a path when it matches the path itself or any parent directory of the
///         path, so <c>bin/</c> ignores everything below <c>bin</c>. Unlike git itself, a later negation can
///         re-include a path below an ignored directory (<c>/bin/</c> followed by
///         <c>!/bin/*.lint-me-anyway.yaml</c>), as yamllint does. Matching is case-sensitive and uses
///         <c>/</c> as the only separator, on every operating system.
///     </para>
///     <para>
///         The set is immutable and safe for concurrent use. Matching performs no I/O.
///     </para>
/// </remarks>
public sealed class IgnorePatternSet
{
    /// <summary>
    ///     The compiled patterns, in order.
    /// </summary>
    private readonly IgnorePattern[] _compiled;

    /// <summary>
    ///     Initializes a new instance of the <see cref="IgnorePatternSet"/> class.
    /// </summary>
    /// <param name="compiled">The compiled patterns, in order.</param>
    private IgnorePatternSet(IgnorePattern[] compiled)
    {
        _compiled = compiled;
        Patterns = [.. compiled.Select(p => p.Text)];
    }

    /// <summary>
    ///     Gets the set that has no patterns and ignores nothing.
    /// </summary>
    public static IgnorePatternSet Empty { get; } = new([]);

    /// <summary>
    ///     Gets the effective pattern lines in order, without blank lines, comments, and unescaped trailing spaces.
    /// </summary>
    public IReadOnlyList<string> Patterns { get; }

    /// <summary>
    ///     Gets a value indicating whether the set has no patterns, so that it ignores nothing.
    /// </summary>
    public bool IsEmpty => _compiled.Length == 0;

    /// <summary>
    ///     Gets a value indicating whether any pattern is a negation. A set without negation can never
    ///     re-include a path, so a directory that it ignores can be skipped without looking inside.
    /// </summary>
    internal bool HasNegation => _compiled.Any(p => p.Negated);

    /// <summary>
    ///     Parses a block of patterns, one per line.
    /// </summary>
    /// <param name="block">The text of the patterns, with lines ended by line feed or carriage return and line feed. Must not be <see langword="null"/>.</param>
    /// <returns>The set of patterns.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="block"/> is <see langword="null"/>.</exception>
    public static IgnorePatternSet Parse(string block)
    {
        ArgumentNullException.ThrowIfNull(block);
        return FromLines(block.Split('\n'));
    }

    /// <summary>
    ///     Parses a list of patterns.
    /// </summary>
    /// <param name="patterns">The patterns; each element is one pattern line and may itself contain several lines. Must not be <see langword="null"/> or contain <see langword="null"/>.</param>
    /// <returns>The set of patterns, which equals the set that <see cref="Parse(string)"/> gives for the elements joined by line feeds.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="patterns"/> or one of its elements is <see langword="null"/>.</exception>
    public static IgnorePatternSet Parse(IEnumerable<string> patterns)
    {
        ArgumentNullException.ThrowIfNull(patterns);
        var lines = new List<string>();
        foreach (var pattern in patterns)
        {
            if (pattern is null)
            {
                throw new ArgumentNullException(nameof(patterns), "A pattern must not be null.");
            }

            lines.AddRange(pattern.Split('\n'));
        }

        return FromLines(lines);
    }

    /// <summary>
    ///     Determines whether a path is ignored.
    /// </summary>
    /// <param name="relativePath">
    ///     The path relative to the root of the patterns, with <c>/</c> as separator. A leading <c>./</c> and
    ///     empty segments are ignored, and a trailing <c>/</c> marks a directory. Must not be <see langword="null"/>.
    /// </param>
    /// <param name="isDirectory">Whether the path is a directory; directory-only patterns match the path itself only then.</param>
    /// <returns>
    ///     <see langword="true"/> when the last pattern that matches the path or one of its parent directories is not a
    ///     negation; <see langword="false"/> when no pattern matches or the last one that does is a negation.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="relativePath"/> is <see langword="null"/>.</exception>
    public bool IsIgnored(string relativePath, bool isDirectory = false)
    {
        ArgumentNullException.ThrowIfNull(relativePath);
        if (_compiled.Length == 0)
        {
            return false;
        }

        // Normalize: drop empty and current-directory segments; a trailing slash marks a directory
        var segments = relativePath.Split('/').Where(s => s.Length > 0 && s != ".").ToList();
        if (segments.Count == 0)
        {
            return false;
        }

        var directory = isDirectory || relativePath.EndsWith('/');

        // The last matching pattern decides
        var decisive = Array.FindLast(_compiled, p => p.Matches(segments, directory));
        return decisive is { Negated: false };
    }

    /// <summary>
    ///     Creates a set from pattern lines.
    /// </summary>
    /// <param name="lines">The lines, which may include blank lines and comments.</param>
    /// <returns>The set of the lines that are patterns.</returns>
    private static IgnorePatternSet FromLines(IEnumerable<string> lines)
    {
        var compiled = lines.Select(IgnorePattern.Parse).OfType<IgnorePattern>().ToArray();
        return compiled.Length == 0 ? Empty : new IgnorePatternSet(compiled);
    }
}
