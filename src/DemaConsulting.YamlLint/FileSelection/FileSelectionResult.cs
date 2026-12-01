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

using System.Collections.ObjectModel;

namespace DemaConsulting.YamlLint.FileSelection;

/// <summary>
///     The outcome of selecting files: the files to lint, in order, and the paths that failed.
/// </summary>
/// <remarks>
///     The record is immutable and safe for concurrent use: the lists are copied when the result is
///     created and are read-only, so neither the creator nor a consumer can change them afterwards.
/// </remarks>
public sealed record FileSelectionResult
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="FileSelectionResult"/> class.
    /// </summary>
    /// <param name="files">The selected files in selection order, without duplicates. Must not be <see langword="null"/> or contain <see langword="null"/>; the list is copied.</param>
    /// <param name="failures">
    ///     The paths that do not exist, are not valid, or are directories that could not be read, in the
    ///     order found. Must not be <see langword="null"/> or contain <see langword="null"/>; the list is copied.
    /// </param>
    /// <exception cref="ArgumentNullException">Thrown when a list or an element of a list is <see langword="null"/>.</exception>
    public FileSelectionResult(IReadOnlyList<SelectedFile> files, IReadOnlyList<FileFailure> failures)
    {
        Files = Copy(files);
        Failures = Copy(failures);
    }

    /// <summary>
    ///     Gets the selected files in selection order, without duplicates, as a read-only list.
    /// </summary>
    public IReadOnlyList<SelectedFile> Files { get; }

    /// <summary>
    ///     Gets the paths that do not exist, are not valid, or are directories that could not be read, in
    ///     the order found, as a read-only list.
    /// </summary>
    public IReadOnlyList<FileFailure> Failures { get; }

    /// <summary>
    ///     Deconstructs the result into its lists.
    /// </summary>
    /// <param name="files">Receives <see cref="Files"/>.</param>
    /// <param name="failures">Receives <see cref="Failures"/>.</param>
    public void Deconstruct(out IReadOnlyList<SelectedFile> files, out IReadOnlyList<FileFailure> failures)
    {
        files = Files;
        failures = Failures;
    }

    /// <summary>
    ///     Copies a list into a read-only list that the caller cannot reach.
    /// </summary>
    /// <typeparam name="T">The type of the elements.</typeparam>
    /// <param name="values">The list to copy.</param>
    /// <returns>The read-only copy.</returns>
    private static ReadOnlyCollection<T> Copy<T>(IReadOnlyList<T> values)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(values);
        var copy = values.ToArray();
        if (Array.IndexOf(copy, null) >= 0)
        {
            throw new ArgumentNullException(nameof(values), "A list must not contain null.");
        }

        return Array.AsReadOnly(copy);
    }
}
