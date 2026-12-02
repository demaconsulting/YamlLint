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

using System.Text;
using System.Text.RegularExpressions;

namespace DemaConsulting.YamlLint.Verify.Verification;

/// <summary>
///     Matches the glob patterns of the suppression file against display paths.
/// </summary>
/// <remarks>
///     <c>*</c> matches any characters except <c>/</c>, <c>**</c> matches any characters including <c>/</c>
///     (<c>**/</c> also matches no folder at all), <c>?</c> matches one character except <c>/</c>, and
///     <c>{a,b}</c> matches any one of the comma-separated alternatives (which are globs themselves). Matching
///     ignores case and uses forward slashes. Stateless and thread-safe.
/// </remarks>
internal static class GlobMatcher
{
    /// <summary>
    ///     Converts a glob to a regular expression.
    /// </summary>
    /// <param name="glob">The glob. Must not be null.</param>
    /// <returns>The regular expression that matches the whole path.</returns>
    /// <exception cref="ArgumentException">Thrown when the braces of the glob are not balanced.</exception>
    public static Regex ToRegex(string glob)
    {
        ArgumentNullException.ThrowIfNull(glob);
        var text = glob.Replace('\\', '/');
        var pattern = new StringBuilder("^");
        var depth = 0;
        var index = 0;
        while (index < text.Length)
        {
            var c = text[index];
            var next = index + 1 < text.Length ? text[index + 1] : ' ';
            var afterNext = index + 2 < text.Length ? text[index + 2] : ' ';
            index++;
            if (c == '*' && next == '*')
            {
                // "**/" also matches no folder at all
                index++;
                if (afterNext == '/')
                {
                    pattern.Append("(?:.*/)?");
                    index++;
                }
                else
                {
                    pattern.Append(".*");
                }
            }
            else if (c == '*')
            {
                pattern.Append("[^/]*");
            }
            else if (c == '?')
            {
                pattern.Append("[^/]");
            }
            else if (c == '{')
            {
                pattern.Append("(?:");
                depth++;
            }
            else if (c == '}' && depth > 0)
            {
                pattern.Append(')');
                depth--;
            }
            else if (c == ',' && depth > 0)
            {
                pattern.Append('|');
            }
            else
            {
                pattern.Append(Regex.Escape(c.ToString()));
            }
        }

        if (depth != 0)
        {
            throw new ArgumentException($"The braces of the glob '{glob}' are not balanced.", nameof(glob));
        }

        pattern.Append('$');
        return new Regex(pattern.ToString(), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(5));
    }
}
