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

namespace DemaConsulting.YamlLint.Tool.Tests.TestSupport;

/// <summary>
///     A write-only stream that fails like a full or broken disk once a failure is switched on.
/// </summary>
/// <remarks>
///     The failures are off when the stream is created, so that the writer that wraps it can be set up; a test
///     switches them on afterwards.
/// </remarks>
internal sealed class FailingStream : Stream
{
    /// <summary>
    ///     Gets or sets a value indicating whether writes and flushes fail.
    /// </summary>
    public bool FailWrites { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether closing the stream fails.
    /// </summary>
    public bool FailClose { get; set; }

    /// <inheritdoc />
    public override bool CanRead => false;

    /// <inheritdoc />
    public override bool CanSeek => false;

    /// <inheritdoc />
    public override bool CanWrite => true;

    /// <inheritdoc />
    public override long Length => throw new NotSupportedException();

    /// <inheritdoc />
    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    /// <inheritdoc />
    public override void Flush()
    {
        if (FailWrites)
        {
            throw new IOException("The disk is full.");
        }
    }

    /// <inheritdoc />
    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    /// <inheritdoc />
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    /// <inheritdoc />
    public override void SetLength(long value) => throw new NotSupportedException();

    /// <inheritdoc />
    public override void Write(byte[] buffer, int offset, int count)
    {
        if (FailWrites)
        {
            throw new IOException("The disk is full.");
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        // Closing fails like the final flush of a full disk
        if (disposing && FailClose)
        {
            throw new IOException("The disk is full.");
        }

        base.Dispose(disposing);
    }
}
