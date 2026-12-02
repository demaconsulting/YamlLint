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
///     An alias that the text uses, and the anchor declaration that it refers to.
/// </summary>
/// <remarks>
///     The token index refers to <see cref="TokenStream.Tokens"/>; the token covers the asterisk and the name.
///     Instances are immutable and safe for concurrent use.
/// </remarks>
/// <param name="Name">The name of the alias, without the asterisk.</param>
/// <param name="TokenIndex">The index of the alias token.</param>
/// <param name="DeclarationIndex">The index in <see cref="AnchorMap.Anchors"/> of the latest declaration of the name before the alias in the same scope, or -1 when the name is not declared.</param>
internal sealed record AliasReference(string Name, int TokenIndex, int DeclarationIndex);
