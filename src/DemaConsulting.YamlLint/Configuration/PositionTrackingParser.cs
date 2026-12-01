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

using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace DemaConsulting.YamlLint.Configuration;

/// <summary>
///     A parser that passes the events of another parser through and remembers where the last one ended.
/// </summary>
/// <remarks>
///     YamlDotNet reports some scanner failures with a plain <see cref="InvalidOperationException"/> that
///     carries no position. Wrapping the parser that feeds the node model lets the loader fall back to the end
///     of the last event that was read, which is the place where the text stopped making sense. The instance
///     is used by one thread for one load and is not shared.
/// </remarks>
internal sealed class PositionTrackingParser : IParser
{
    /// <summary>
    ///     The parser that supplies the events.
    /// </summary>
    private readonly IParser _inner;

    /// <summary>
    ///     Initializes a new instance of the <see cref="PositionTrackingParser"/> class.
    /// </summary>
    /// <param name="inner">The parser to read events from. Must not be <see langword="null"/>.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="inner"/> is <see langword="null"/>.</exception>
    public PositionTrackingParser(IParser inner)
    {
        ArgumentNullException.ThrowIfNull(inner);
        _inner = inner;
    }

    /// <summary>
    ///     Gets the end of the last event that was read, or <see langword="null"/> when none was read yet.
    /// </summary>
    public Mark? LastEnd { get; private set; }

    /// <inheritdoc/>
    public ParsingEvent? Current => _inner.Current;

    /// <inheritdoc/>
    public bool MoveNext()
    {
        var moved = _inner.MoveNext();
        if (moved && _inner.Current is { } current)
        {
            LastEnd = current.End;
        }

        return moved;
    }
}
