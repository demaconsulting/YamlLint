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
///     A key that a mapping repeats: the entry that repeats it and the first entry with the same key.
/// </summary>
/// <remarks>
///     A fixer that keeps the last value of a repeated key removes the tokens of <see cref="Original"/> from its
///     key token up to its end token; every entry in between stays. Instances are immutable and safe for
///     concurrent use.
/// </remarks>
/// <param name="Key">The decoded key.</param>
/// <param name="Original">The first entry of the mapping with this key.</param>
/// <param name="Duplicate">The entry that repeats the key, which the rule reports.</param>
internal sealed record KeyDuplicate(string Key, MappingKeyEntry Original, MappingKeyEntry Duplicate);
