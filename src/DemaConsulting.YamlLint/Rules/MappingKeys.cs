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
///     One mapping of the token view: its extent and its entries in document order.
/// </summary>
/// <param name="StartTokenIndex">The index of the token that starts the mapping: the block mapping start or the opening brace.</param>
/// <param name="EndTokenIndex">The index of the token that ends the mapping: the block end or the closing brace; the number of checked tokens when the mapping was not closed before a syntax error.</param>
/// <param name="IsFlow">Whether the mapping is written with braces.</param>
/// <param name="Entries">The entries of the mapping in document order; a read-only list.</param>
internal sealed record MappingKeys(int StartTokenIndex, int EndTokenIndex, bool IsFlow, IReadOnlyList<MappingKeyEntry> Entries);
