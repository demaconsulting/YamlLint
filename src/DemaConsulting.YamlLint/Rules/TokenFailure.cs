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
///     Where and why the YAML scanner stopped before the end of the text.
/// </summary>
/// <remarks>
///     The failure is data, not an exception: a text that is not well-formed YAML still has the tokens that
///     were read before the scanner stopped. The message is diagnostic text for tests and logs; no type of the
///     YAML library is exposed. Instances are immutable and safe for concurrent use.
/// </remarks>
internal sealed class TokenFailure
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="TokenFailure"/> class.
    /// </summary>
    /// <param name="position">The position where the scanner stopped.</param>
    /// <param name="message">The reason of the failure. Must not be <see langword="null"/>.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="message"/> is <see langword="null"/>.</exception>
    public TokenFailure(SourcePosition position, string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        Position = position;
        Message = message;
    }

    /// <summary>
    ///     Gets the position where the scanner stopped.
    /// </summary>
    public SourcePosition Position { get; }

    /// <summary>
    ///     Gets the reason of the failure, for diagnostics.
    /// </summary>
    public string Message { get; }
}
