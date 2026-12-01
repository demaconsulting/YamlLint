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
///     The kind of a token of the YAML token stream.
/// </summary>
/// <remarks>
///     The kinds are those of the YAML scanner, without any type of the YAML library. Some tokens are
///     synthetic and have no text: the block collection starts and ends, and the key indicator of a simple key.
///     The enumeration is immutable and safe for concurrent use.
/// </remarks>
internal enum TokenKind
{
    /// <summary>
    ///     The start of the stream; it has no text.
    /// </summary>
    StreamStart,

    /// <summary>
    ///     The end of the stream; it has no text.
    /// </summary>
    StreamEnd,

    /// <summary>
    ///     A <c>%YAML</c> or <c>%TAG</c> directive.
    /// </summary>
    Directive,

    /// <summary>
    ///     The document start marker <c>---</c>.
    /// </summary>
    DocumentStart,

    /// <summary>
    ///     The document end marker <c>...</c>.
    /// </summary>
    DocumentEnd,

    /// <summary>
    ///     The start of a block sequence; it has no text.
    /// </summary>
    BlockSequenceStart,

    /// <summary>
    ///     The start of a block mapping; it has no text.
    /// </summary>
    BlockMappingStart,

    /// <summary>
    ///     The end of a block collection; it has no text.
    /// </summary>
    BlockEnd,

    /// <summary>
    ///     The opening bracket <c>[</c> of a flow sequence.
    /// </summary>
    FlowSequenceStart,

    /// <summary>
    ///     The closing bracket <c>]</c> of a flow sequence.
    /// </summary>
    FlowSequenceEnd,

    /// <summary>
    ///     The opening brace <c>{</c> of a flow mapping.
    /// </summary>
    FlowMappingStart,

    /// <summary>
    ///     The closing brace <c>}</c> of a flow mapping.
    /// </summary>
    FlowMappingEnd,

    /// <summary>
    ///     The hyphen <c>-</c> of a block sequence entry.
    /// </summary>
    BlockEntry,

    /// <summary>
    ///     The comma <c>,</c> between the entries of a flow collection.
    /// </summary>
    FlowEntry,

    /// <summary>
    ///     The key indicator: the question mark <c>?</c> of an explicit key, or an empty token that stands at
    ///     the start of a simple key.
    /// </summary>
    Key,

    /// <summary>
    ///     The value indicator: the colon <c>:</c> after a key.
    /// </summary>
    Value,

    /// <summary>
    ///     An alias, such as <c>*name</c>.
    /// </summary>
    Alias,

    /// <summary>
    ///     An anchor, such as <c>&amp;name</c>.
    /// </summary>
    Anchor,

    /// <summary>
    ///     A tag, such as <c>!!str</c>.
    /// </summary>
    Tag,

    /// <summary>
    ///     A scalar of any style; <see cref="SourceToken.ScalarStyle"/> tells which.
    /// </summary>
    Scalar
}
