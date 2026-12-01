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

namespace DemaConsulting.YamlLint.Tool.Cli;

/// <summary>
///     Something that prevented part of a lint run, as the JSON report lists it: a configuration error, or a
///     path or file that could not be checked.
/// </summary>
/// <param name="Kind">
///     <see cref="ConfigurationKind"/> for an error in the configuration, <see cref="FileKind"/> for a path
///     or file that could not be selected, read, or decoded.
/// </param>
/// <param name="File">The file or path the failure is about, or <see langword="null"/> when there is none.</param>
/// <param name="Line">The 1-based line of the failure, or <see langword="null"/> when it is not known.</param>
/// <param name="Column">The 1-based column of the failure, or <see langword="null"/> when it is not known.</param>
/// <param name="Message">The description of the failure.</param>
internal sealed record ReportedFailure(string Kind, string? File, int? Line, int? Column, string Message)
{
    /// <summary>
    ///     The kind of an error in the configuration.
    /// </summary>
    public const string ConfigurationKind = "configuration";

    /// <summary>
    ///     The kind of a path or file that could not be checked.
    /// </summary>
    public const string FileKind = "file";
}
