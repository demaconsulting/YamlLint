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
///     A plain scalar of a document, as the rules for truthy, octal, and float values see it.
/// </summary>
/// <remarks>
///     Quoted and block scalars are never plain scalars: they are strings, whatever their text says. The text
///     is the text of the scalar as written. A plain scalar that spans several lines has a line break in its
///     text, so it never equals a word or a number. Instances are immutable and safe for concurrent use.
/// </remarks>
/// <param name="Token">The scalar token, with its exact extent in the document.</param>
/// <param name="Text">The text of the scalar as written in the document.</param>
/// <param name="FollowsTag">Whether a tag, such as <c>!!str</c>, stands before the scalar, with or without an anchor in either order.</param>
/// <param name="IsKey">Whether the token before the scalar is the key indicator of a mapping key.</param>
/// <param name="IsYaml12">Whether the document is declared as YAML 1.2 by a <c>%YAML 1.2</c> directive.</param>
internal readonly record struct PlainScalar(SourceToken Token, string Text, bool FollowsTag, bool IsKey, bool IsYaml12);
