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
///     Finds the plain scalars of a document, with the context that the rules for truthy, octal, and float
///     values need.
/// </summary>
/// <remarks>
///     <para>
///         Only plain scalars are returned: a quoted or block scalar is a string whatever its text says, so
///         the value rules never check it. For each scalar the scanner tells whether a tag stands before it,
///         before or after an anchor (an explicit type such as <c>!!str</c> or <c>!!bool</c> overrides the plain
///         text), whether it is a mapping key, and whether the document declares YAML 1.2. The declared version
///         is the one of the
///         last <c>%YAML</c> directive and ends at a document end marker (<c>...</c>), as in yamllint; a
///         document without a directive is read as YAML 1.1.
///     </para>
///     <para>
///         The scanner reads the tokens that the scanner of the YAML library settled
///         (<see cref="TokenStream.CheckedCount"/>). It keeps no state between calls and is safe for
///         concurrent use; it is synchronous and cannot be canceled. The scanner of the YAML library reads the colon of
///         <c>{key:}</c> and <c>[key:]</c> as the last character of the plain key; this unit gives such a key without the
///         colon, as yamllint reads it.
///     </para>
/// </remarks>
internal static class PlainScalarScanner
{
    /// <summary>
    ///     The text that starts a version directive.
    /// </summary>
    private const string VersionDirective = "%YAML";

    /// <summary>
    ///     Finds the plain scalars of a document in token order.
    /// </summary>
    /// <param name="document">The document to read. Must not be <see langword="null"/>.</param>
    /// <returns>The plain scalars that the scanner settled, in the order of the document.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="document"/> is <see langword="null"/>.</exception>
    public static IReadOnlyList<PlainScalar> Scan(SourceDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        var stream = document.Tokens;
        var result = new List<PlainScalar>();
        var yaml12 = false;
        for (var i = 0; i < stream.CheckedCount; i++)
        {
            var token = stream.Tokens[i];
            switch (token.Kind)
            {
                case TokenKind.Directive:
                    var version = ReadVersion(document.Text, token);
                    if (version is not null)
                    {
                        yaml12 = version.Value;
                    }

                    break;
                case TokenKind.DocumentEnd:
                    yaml12 = false;
                    break;
                case TokenKind.Scalar when token.ScalarStyle == TokenScalarStyle.Plain:
                    var previous = i > 0 ? stream.Tokens[i - 1] : null;
                    var scalarToken = token;
                    var text = document.Text[token.Start.Index..token.End.Index];

                    // The YAML scanner reads the colon of "{key:}" and "[key:]" as the last character of the key,
                    // where the colon is the value indicator; take it off so that the key has its own text and extent
                    if (text.Length > 1
                        && text[^1] == ':'
                        && i + 1 < stream.Tokens.Count
                        && stream.Tokens[i + 1].Kind is TokenKind.FlowMappingEnd or TokenKind.FlowSequenceEnd)
                    {
                        text = text[..^1];
                        scalarToken = new SourceToken(
                            TokenKind.Scalar,
                            token.Start,
                            document.GetPosition(token.End.Index - 1),
                            TokenScalarStyle.Plain);
                    }

                    result.Add(new PlainScalar(
                        scalarToken,
                        text,
                        HasTag(stream, i),
                        previous?.Kind == TokenKind.Key,
                        yaml12));
                    break;
            }
        }

        return result.AsReadOnly();
    }

    /// <summary>
    ///     Determines whether a scalar carries an explicit tag among its node properties.
    /// </summary>
    /// <param name="stream">The token view.</param>
    /// <param name="index">The index of the scalar token.</param>
    /// <returns>
    ///     <see langword="true"/> when a tag stands before the scalar, with or without an anchor, in either order
    ///     (<c>!!str &amp;x yes</c> or <c>&amp;x !!str yes</c>).
    /// </returns>
    private static bool HasTag(TokenStream stream, int index)
    {
        for (var i = index - 1; i >= 0; i--)
        {
            switch (stream.Tokens[i].Kind)
            {
                case TokenKind.Tag:
                    return true;
                case TokenKind.Anchor:
                    continue;
                default:
                    return false;
            }
        }

        return false;
    }

    /// <summary>
    ///     Reads whether a directive declares YAML 1.2.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="token">The directive token.</param>
    /// <returns>
    ///     <see langword="true"/> for <c>%YAML 1.2</c>, <see langword="false"/> for any other version, and
    ///     <see langword="null"/> when the directive is not a version directive.
    /// </returns>
    private static bool? ReadVersion(string text, SourceToken token)
    {
        var directive = text[token.Start.Index..token.End.Index];
        if (!directive.StartsWith(VersionDirective, StringComparison.Ordinal))
        {
            return null;
        }

        var version = directive[VersionDirective.Length..].Trim(' ', '\t');
        return string.Equals(version, "1.2", StringComparison.Ordinal);
    }
}
