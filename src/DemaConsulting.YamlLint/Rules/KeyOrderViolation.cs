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
///     A key that a mapping lists out of order: the entry and the key it must follow.
/// </summary>
/// <remarks>
///     A fixer that sorts a mapping orders the entries of <see cref="Mapping"/> that are not ignored by their key
///     and keeps every other part of the text, such as the comments between entries, with the entry it belongs
///     to. Instances are immutable and safe for concurrent use.
/// </remarks>
/// <param name="Mapping">The mapping that contains the entry, with all of its entries in document order.</param>
/// <param name="Entry">The entry that is out of order, which the rule reports.</param>
/// <param name="Previous">The last entry before it that was in order and is not ignored; the key of <paramref name="Entry"/> sorts before its key.</param>
internal sealed record KeyOrderViolation(MappingKeys Mapping, MappingKeyEntry Entry, MappingKeyEntry Previous);
