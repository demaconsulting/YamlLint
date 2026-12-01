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

namespace DemaConsulting.YamlLint.FileSelection;

/// <summary>
///     One compiled segment of an ignore pattern: either the recursive wildcard <c>**</c> or a glob that
///     matches exactly one path segment.
/// </summary>
/// <remarks>
///     A glob supports <c>*</c> (any run of characters), <c>?</c> (one character), character classes
///     (<c>[abc]</c>, ranges <c>[a-z]</c>, negation with <c>!</c> or <c>^</c>, and the POSIX names such as
///     <c>[:digit:]</c>), and the escape <c>\</c> for the next character. A <c>[</c> without a closing
///     <c>]</c> is an ordinary character. Wildcards never match the path separator because a segment
///     contains none. Matching is case-sensitive and counts one Unicode code point per <c>?</c> and per
///     class, so a character outside the Basic Multilingual Plane is one character. Instances are immutable
///     and safe for concurrent use.
/// </remarks>
internal sealed class GlobSegment
{
    /// <summary>
    ///     The compiled tokens of the glob; empty for the recursive wildcard.
    /// </summary>
    private readonly Token[] _tokens;

    /// <summary>
    ///     Initializes a new instance of the <see cref="GlobSegment"/> class.
    /// </summary>
    /// <param name="tokens">The compiled tokens.</param>
    /// <param name="isGlobstar">Whether the segment is the recursive wildcard <c>**</c>.</param>
    private GlobSegment(Token[] tokens, bool isGlobstar)
    {
        _tokens = tokens;
        IsGlobstar = isGlobstar;
    }

    /// <summary>
    ///     The kinds of token that a glob compiles to.
    /// </summary>
    private enum TokenKind
    {
        /// <summary>One specific character.</summary>
        Literal,

        /// <summary>Any one character (<c>?</c>).</summary>
        AnyCharacter,

        /// <summary>Any run of characters, including none (<c>*</c>).</summary>
        Star,

        /// <summary>One character from a class.</summary>
        Class
    }

    /// <summary>
    ///     Gets the segment that stands for the recursive wildcard <c>**</c>.
    /// </summary>
    public static GlobSegment Globstar { get; } = new([], true);

    /// <summary>
    ///     Gets a value indicating whether this segment is the recursive wildcard <c>**</c>, which matches
    ///     any number of path segments.
    /// </summary>
    public bool IsGlobstar { get; }

    /// <summary>
    ///     Compiles the text of one pattern segment.
    /// </summary>
    /// <param name="text">The segment text, without separators. Must not be <see langword="null"/>.</param>
    /// <returns>The compiled segment. The text <c>**</c> compiles to <see cref="Globstar"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="text"/> is <see langword="null"/>.</exception>
    public static GlobSegment Compile(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text == "**")
        {
            return Globstar;
        }

        var points = ToCodePoints(text);
        var tokens = new List<Token>();
        var index = 0;
        while (index < points.Length)
        {
            index = CompileNext(points, index, tokens);
        }

        return new GlobSegment([.. tokens], false);
    }

    /// <summary>
    ///     Determines whether this glob matches a whole path segment.
    /// </summary>
    /// <param name="segment">The path segment. Must not be <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when the glob matches the whole segment; otherwise <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="segment"/> is <see langword="null"/>.</exception>
    public bool Matches(string segment)
    {
        ArgumentNullException.ThrowIfNull(segment);
        if (IsGlobstar)
        {
            return true;
        }

        // Iterative matching with a single backtrack point: the most recent star can absorb more characters
        var text = ToCodePoints(segment);
        var tokenIndex = 0;
        var textIndex = 0;
        var starToken = -1;
        var starText = 0;
        while (textIndex < text.Length)
        {
            if (tokenIndex < _tokens.Length && _tokens[tokenIndex].Kind == TokenKind.Star)
            {
                starToken = tokenIndex++;
                starText = textIndex;
            }
            else if (tokenIndex < _tokens.Length && _tokens[tokenIndex].Matches(text[textIndex]))
            {
                tokenIndex++;
                textIndex++;
            }
            else if (starToken >= 0)
            {
                starText++;
                textIndex = starText;
                tokenIndex = starToken + 1;
            }
            else
            {
                return false;
            }
        }

        // The remaining tokens must all be stars, which can match nothing
        while (tokenIndex < _tokens.Length && _tokens[tokenIndex].Kind == TokenKind.Star)
        {
            tokenIndex++;
        }

        return tokenIndex == _tokens.Length;
    }

    /// <summary>
    ///     Converts a text to its Unicode code points; an unpaired surrogate is kept as its own value.
    /// </summary>
    /// <param name="text">The text to convert.</param>
    /// <returns>The code points of the text.</returns>
    private static int[] ToCodePoints(string text)
    {
        var points = new List<int>(text.Length);
        var index = 0;
        while (index < text.Length)
        {
            if (Rune.TryGetRuneAt(text, index, out var rune))
            {
                points.Add(rune.Value);
                index += rune.Utf16SequenceLength;
            }
            else
            {
                points.Add(text[index]);
                index++;
            }
        }

        return [.. points];
    }

    /// <summary>
    ///     Compiles the token that starts at an index and adds it to the list.
    /// </summary>
    /// <param name="points">The code points of the segment.</param>
    /// <param name="index">The index of the first code point of the token.</param>
    /// <param name="tokens">The list that receives the token.</param>
    /// <returns>The index after the code points that the token used.</returns>
    private static int CompileNext(int[] points, int index, List<Token> tokens)
    {
        var point = points[index];
        switch (point)
        {
            case '\\' when index + 1 < points.Length:
                // An escape makes the next character an ordinary one
                tokens.Add(new Token(TokenKind.Literal, points[index + 1], null));
                return index + 2;

            case '*':
                // Consecutive stars are the same as one
                if (tokens.Count == 0 || tokens[^1].Kind != TokenKind.Star)
                {
                    tokens.Add(new Token(TokenKind.Star, 0, null));
                }

                return index + 1;

            case '?':
                tokens.Add(new Token(TokenKind.AnyCharacter, 0, null));
                return index + 1;

            case '[':
                var characterClass = CharacterClass.TryParse(points, index, out var next);
                if (characterClass is not null)
                {
                    tokens.Add(new Token(TokenKind.Class, 0, characterClass));
                    return next;
                }

                // An unterminated class is an ordinary character
                tokens.Add(new Token(TokenKind.Literal, point, null));
                return index + 1;

            default:
                tokens.Add(new Token(TokenKind.Literal, point, null));
                return index + 1;
        }
    }

    /// <summary>
    ///     One token of a compiled glob.
    /// </summary>
    /// <param name="Kind">The kind of token.</param>
    /// <param name="Value">The character of a literal token.</param>
    /// <param name="Class">The class of a class token.</param>
    private readonly record struct Token(TokenKind Kind, int Value, CharacterClass? Class)
    {
        /// <summary>
        ///     Determines whether this token matches one character.
        /// </summary>
        /// <param name="point">The code point to test.</param>
        /// <returns><see langword="true"/> when the token matches the code point; otherwise <see langword="false"/>.</returns>
        public bool Matches(int point) => Kind switch
        {
            TokenKind.Literal => Value == point,
            TokenKind.AnyCharacter => true,
            TokenKind.Class => Class!.Contains(point),
            _ => false
        };
    }

    /// <summary>
    ///     A character class such as <c>[a-z]</c> or <c>[!0-9]</c>.
    /// </summary>
    private sealed class CharacterClass
    {
        /// <summary>
        ///     The POSIX class names that a class may contain, such as <c>[:digit:]</c>.
        /// </summary>
        private static readonly string[] PosixNames =
        [
            "alnum", "alpha", "blank", "cntrl", "digit", "graph", "lower", "print", "punct", "space", "upper", "xdigit"
        ];

        /// <summary>
        ///     The inclusive ranges of the class; a single character is a range of one.
        /// </summary>
        private readonly List<(int From, int To)> _ranges = [];

        /// <summary>
        ///     The POSIX class names of the class.
        /// </summary>
        private readonly List<string> _named = [];

        /// <summary>
        ///     Whether the class matches the characters that it does not list.
        /// </summary>
        private readonly bool _negated;

        /// <summary>
        ///     Initializes a new instance of the <see cref="CharacterClass"/> class.
        /// </summary>
        /// <param name="negated">Whether the class is negated.</param>
        private CharacterClass(bool negated) => _negated = negated;

        /// <summary>
        ///     Parses a class that starts at an opening bracket.
        /// </summary>
        /// <param name="points">The code points of the segment.</param>
        /// <param name="start">The index of the opening bracket.</param>
        /// <param name="next">The index after the closing bracket when the class is complete.</param>
        /// <returns>The class, or <see langword="null"/> when there is no closing bracket.</returns>
        public static CharacterClass? TryParse(int[] points, int start, out int next)
        {
            var index = start + 1;
            var negated = index < points.Length && (points[index] == '!' || points[index] == '^');
            if (negated)
            {
                index++;
            }

            var result = new CharacterClass(negated);
            var first = true;
            while (index < points.Length)
            {
                // A closing bracket right after the opening one is an ordinary member
                if (points[index] == ']' && !first)
                {
                    next = index + 1;
                    return result;
                }

                first = false;
                index = result.ParseMember(points, index);
            }

            next = start;
            return null;
        }

        /// <summary>
        ///     Determines whether the class matches a character.
        /// </summary>
        /// <param name="point">The code point to test.</param>
        /// <returns><see langword="true"/> when the character is accepted by the class; otherwise <see langword="false"/>.</returns>
        public bool Contains(int point)
        {
            var listed = _ranges.Any(r => point >= r.From && point <= r.To) || _named.Any(n => InPosixClass(n, point));
            return listed != _negated;
        }

        /// <summary>
        ///     Determines whether an ASCII character belongs to a POSIX class.
        /// </summary>
        /// <param name="name">The POSIX class name.</param>
        /// <param name="point">The code point to test; characters outside ASCII belong to no class.</param>
        /// <returns><see langword="true"/> when the character belongs to the class; otherwise <see langword="false"/>.</returns>
        private static bool InPosixClass(string name, int point)
        {
            if (point > 127)
            {
                return false;
            }

            var c = (char)point;
            var visible = c is > ' ' and not '\u007f';
            return name switch
            {
                "alnum" => char.IsAsciiLetterOrDigit(c),
                "alpha" => char.IsAsciiLetter(c),
                "blank" => c is ' ' or '\t',
                "cntrl" => char.IsControl(c),
                "digit" => char.IsAsciiDigit(c),
                "graph" => visible,
                "lower" => char.IsAsciiLetterLower(c),
                "print" => visible || c == ' ',
                "punct" => visible && !char.IsAsciiLetterOrDigit(c),
                "space" => c is ' ' or (>= '\t' and <= '\r'),
                "upper" => char.IsAsciiLetterUpper(c),
                "xdigit" => char.IsAsciiHexDigit(c),
                _ => false
            };
        }

        /// <summary>
        ///     Parses one member of the class: a POSIX name, a range, or a single character.
        /// </summary>
        /// <param name="points">The code points of the segment.</param>
        /// <param name="index">The index of the first code point of the member.</param>
        /// <returns>The index after the member.</returns>
        private int ParseMember(int[] points, int index)
        {
            var named = TryParseNamed(points, index, out var afterName);
            if (named is not null)
            {
                _named.Add(named);
                return afterName;
            }

            // Read the first character of the member, which may be escaped
            var from = ReadCharacter(points, index, out index);

            // A hyphen between two characters makes a range; a hyphen before the closing bracket is ordinary
            if (index + 1 < points.Length && points[index] == '-' && points[index + 1] != ']')
            {
                var to = ReadCharacter(points, index + 1, out index);
                _ranges.Add((from, to));
                return index;
            }

            _ranges.Add((from, from));
            return index;
        }

        /// <summary>
        ///     Reads one possibly escaped character.
        /// </summary>
        /// <param name="points">The code points of the segment.</param>
        /// <param name="index">The index of the character or of its escape.</param>
        /// <param name="next">The index after the character.</param>
        /// <returns>The character.</returns>
        private static int ReadCharacter(int[] points, int index, out int next)
        {
            if (points[index] == '\\' && index + 1 < points.Length)
            {
                next = index + 2;
                return points[index + 1];
            }

            next = index + 1;
            return points[index];
        }

        /// <summary>
        ///     Tries to read a POSIX class name such as <c>[:alpha:]</c>.
        /// </summary>
        /// <param name="points">The code points of the segment.</param>
        /// <param name="index">The index of the candidate opening bracket.</param>
        /// <param name="next">The index after the name when one is read.</param>
        /// <returns>The class name, or <see langword="null"/> when there is no known name at the index.</returns>
        private static string? TryParseNamed(int[] points, int index, out int next)
        {
            next = index;
            if (points[index] != '[' || index + 1 >= points.Length || points[index + 1] != ':')
            {
                return null;
            }

            // Find the closing colon and bracket
            for (var close = index + 2; close + 1 < points.Length; close++)
            {
                if (points[close] != ':' || points[close + 1] != ']')
                {
                    continue;
                }

                // Only ASCII letters can form a known name, so any other code point is mapped to a placeholder
                var name = string.Concat(points[(index + 2)..close].Select(p => p < 128 ? (char)p : '?'));
                if (!PosixNames.Contains(name, StringComparer.Ordinal))
                {
                    return null;
                }

                next = close + 2;
                return name;
            }

            return null;
        }
    }
}
