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
///     Identifies the kind of value that an <see cref="OptionValue"/> holds.
/// </summary>
/// <remarks>
///     The kinds mirror the value shapes that yamllint rule options use in configuration files: a flag,
///     a whole number, a piece of text (including enumerated choices), and a list of text values.
///     The enumeration is immutable and safe for concurrent use.
/// </remarks>
public enum OptionKind
{
    /// <summary>
    ///     The value is a boolean flag.
    /// </summary>
    Boolean,

    /// <summary>
    ///     The value is a whole number.
    /// </summary>
    Integer,

    /// <summary>
    ///     The value is a piece of text, which includes enumerated choices.
    /// </summary>
    Text,

    /// <summary>
    ///     The value is a list of text values.
    /// </summary>
    List
}
