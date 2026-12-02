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
///     The anchors that a text declares and the aliases that it uses, as the <c>anchors</c> rule and a fixer see
///     them.
/// </summary>
/// <remarks>
///     <para>
///         Anchors are known from their declaration to the next document start marker (<c>---</c>) or the end of
///         the text, which is yamllint's rule for which aliases are declared: a document that follows a document end
///         marker (<c>...</c>) without a start marker shares the anchors of the document before it. An alias refers
///         to the latest declaration of its name before it in the same scope, so an anchor that is declared again
///         shadows the earlier one from then on. The anchors of the last scope are only complete when the scanner
///         read the whole text; after a failure their <see cref="AnchorDeclaration.IsLastOfScope"/> is
///         <see langword="false"/>.
///     </para>
///     <para>
///         Only the tokens that the stream allows rules to check are read (see
///         <see cref="TokenStream.CheckedCount"/>). The lists are in document order and read-only; instances are
///         immutable and safe for concurrent use.
///     </para>
/// </remarks>
internal sealed class AnchorMap
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="AnchorMap"/> class.
    /// </summary>
    /// <param name="anchors">The declarations in document order.</param>
    /// <param name="aliases">The aliases in document order.</param>
    private AnchorMap(IReadOnlyList<AnchorDeclaration> anchors, IReadOnlyList<AliasReference> aliases)
    {
        Anchors = anchors;
        Aliases = aliases;
    }

    /// <summary>
    ///     Gets the anchor declarations in document order.
    /// </summary>
    public IReadOnlyList<AnchorDeclaration> Anchors { get; }

    /// <summary>
    ///     Gets the aliases in document order.
    /// </summary>
    public IReadOnlyList<AliasReference> Aliases { get; }

    /// <summary>
    ///     Reads the anchors and aliases of a token view.
    /// </summary>
    /// <param name="stream">The token view. Must not be <see langword="null"/>.</param>
    /// <returns>The anchors and aliases; both lists are empty when the text has neither.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="stream"/> is <see langword="null"/>.</exception>
    public static AnchorMap Read(TokenStream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        var names = new List<string>();
        var tokenIndexes = new List<int>();
        var scopes = new List<int>();
        var repeats = new List<bool>();
        var uses = new List<int>();
        var aliases = new List<AliasReference>();

        // The latest declaration of each name in the current scope
        var current = new Dictionary<string, int>(StringComparer.Ordinal);
        var scope = 0;
        var lastOfScope = new HashSet<int>();
        for (var i = 0; i < stream.CheckedCount; i++)
        {
            var token = stream.Tokens[i];
            switch (token.Kind)
            {
                case TokenKind.DocumentStart:
                    lastOfScope.UnionWith(current.Values);
                    current.Clear();
                    scope++;
                    break;
                case TokenKind.StreamEnd:
                    lastOfScope.UnionWith(current.Values);
                    current.Clear();
                    break;
                case TokenKind.Anchor:
                    names.Add(token.Value);
                    tokenIndexes.Add(i);
                    scopes.Add(scope);
                    repeats.Add(current.ContainsKey(token.Value));
                    uses.Add(0);
                    current[token.Value] = names.Count - 1;
                    break;
                case TokenKind.Alias:
                    var declaration = current.TryGetValue(token.Value, out var found) ? found : -1;
                    if (declaration >= 0)
                    {
                        uses[declaration]++;
                    }

                    aliases.Add(new AliasReference(token.Value, i, declaration));
                    break;
            }
        }

        var anchors = new List<AnchorDeclaration>(names.Count);
        for (var i = 0; i < names.Count; i++)
        {
            anchors.Add(new AnchorDeclaration(names[i], tokenIndexes[i], scopes[i], repeats[i], uses[i], lastOfScope.Contains(i)));
        }

        return new AnchorMap(anchors.AsReadOnly(), aliases.AsReadOnly());
    }
}
