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
///     A list of regular expressions from a rule option, which match a text when any of them matches anywhere in it.
/// </summary>
/// <remarks>
///     Rules that take patterns (<c>ignored-keys</c>, <c>extra-required</c>, <c>extra-allowed</c>) read them with
///     <see cref="OptionReader.ReadPatterns"/>, which compiles each pattern with a time limit. A pattern that runs
///     over the limit on a text is treated as not matching it, so that a pattern that backtracks without end cannot
///     stop the linter. The set is immutable and safe for concurrent use.
/// </remarks>
internal sealed class PatternSet
{
    /// <summary>
    ///     The longest time that one pattern may take to search one text.
    /// </summary>
    public static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(2);

    /// <summary>
    ///     The compiled patterns.
    /// </summary>
    private readonly IReadOnlyList<Regex> _patterns;

    /// <summary>
    ///     Initializes a new instance of the <see cref="PatternSet"/> class.
    /// </summary>
    /// <param name="patterns">The compiled patterns. Must not be <see langword="null"/>.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="patterns"/> is <see langword="null"/>.</exception>
    public PatternSet(IReadOnlyList<Regex> patterns)
    {
        ArgumentNullException.ThrowIfNull(patterns);
        _patterns = [.. patterns];
    }

    /// <summary>
    ///     Gets the empty set, which matches no text.
    /// </summary>
    public static PatternSet Empty { get; } = new([]);

    /// <summary>
    ///     Gets the number of patterns in the set.
    /// </summary>
    public int Count => _patterns.Count;

    /// <summary>
    ///     Determines whether any pattern matches anywhere in a text.
    /// </summary>
    /// <param name="text">The text. Must not be <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when a pattern matches; <see langword="false"/> for the empty set and when every matching attempt ran over the time limit.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="text"/> is <see langword="null"/>.</exception>
    public bool IsMatch(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        foreach (var pattern in _patterns)
        {
            try
            {
                if (pattern.IsMatch(text))
                {
                    return true;
                }
            }
            catch (RegexMatchTimeoutException)
            {
                // A pattern that cannot decide in time does not match
            }
        }

        return false;
    }
}
