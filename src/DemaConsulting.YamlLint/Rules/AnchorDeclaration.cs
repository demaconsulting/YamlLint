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
///     An anchor that the text declares.
/// </summary>
/// <remarks>
///     The token index refers to <see cref="TokenStream.Tokens"/>; the token covers the ampersand and the name. A
///     fixer that renames an anchor changes that token and the tokens of the aliases that refer to it (see
///     <see cref="AliasReference.DeclarationIndex"/>). Instances are immutable and safe for concurrent use.
/// </remarks>
/// <param name="Name">The name of the anchor, without the ampersand.</param>
/// <param name="TokenIndex">The index of the anchor token.</param>
/// <param name="Scope">The number of the scope in which the anchor is declared: anchors are known from their declaration to the next document start marker.</param>
/// <param name="RepeatsEarlier">Whether an anchor with the same name was declared earlier in the same scope.</param>
/// <param name="UseCount">The number of aliases that refer to this declaration.</param>
/// <param name="IsLastOfScope">Whether the scope ended after this declaration and no later declaration in the scope has the same name.</param>
internal sealed record AnchorDeclaration(
    string Name,
    int TokenIndex,
    int Scope,
    bool RepeatsEarlier,
    int UseCount,
    bool IsLastOfScope);
