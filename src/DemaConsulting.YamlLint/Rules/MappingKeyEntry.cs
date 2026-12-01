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
///     One entry of a mapping, as found in the token view: where its key starts, which scalar the key is, and
///     which tokens the entry covers up to the next entry.
/// </summary>
/// <remarks>
///     The token indexes refer to <see cref="TokenStream.Tokens"/>. The tokens from <see cref="KeyTokenIndex"/> up
///     to, but not including, <see cref="EndTokenIndex"/> are the key, the value indicator, and the whole value of
///     the entry, including every nested collection; the comma that follows an entry of a flow mapping and the
///     block end of a block mapping are not part of it. The comments of the entry are found through the comment
///     view of the stream. A fixer that removes, moves, or reorders an entry uses these spans. Instances are
///     immutable and safe for concurrent use.
/// </remarks>
/// <param name="KeyTokenIndex">The index of the key token that starts the entry: the question mark of an explicit key, or the empty token at the start of a simple key.</param>
/// <param name="ScalarTokenIndex">The index of the scalar token that is the key, or -1 when the key is not a scalar that directly follows the key token, for example when it has an anchor or tag or is a collection.</param>
/// <param name="Key">The decoded value of the key scalar; <see langword="null"/> when <paramref name="ScalarTokenIndex"/> is -1.</param>
/// <param name="EndTokenIndex">The index of the first token after the entry.</param>
internal sealed record MappingKeyEntry(int KeyTokenIndex, int ScalarTokenIndex, string? Key, int EndTokenIndex);
