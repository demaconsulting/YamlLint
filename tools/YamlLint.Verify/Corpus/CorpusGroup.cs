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

namespace DemaConsulting.YamlLint.Verify.Corpus;

/// <summary>
///     The corpus category and source a file belongs to, derived from its path.
/// </summary>
/// <remarks>
///     <para>
///         A file below <c>.corpus/&lt;category&gt;/&lt;source&gt;/</c> belongs to that source of that category
///         (<c>.corpus/spec/alpha/files/001/in.yaml</c> is in category <c>spec</c>, source <c>spec/alpha</c>). A
///         file below the DEMA root, when the DEMA repositories are verified, is in category and source
///         <c>dema</c>. Every other file is in <c>other</c>.
///     </para>
///     <para>
///         The derivation looks at the path only; it never touches the file system. Immutable.
///     </para>
/// </remarks>
/// <param name="Category">The category, for example <c>spec</c>.</param>
/// <param name="Source">The source including its category, for example <c>spec/alpha</c>.</param>
internal readonly record struct CorpusGroup(string Category, string Source)
{
    /// <summary>
    ///     The name of the corpus folder.
    /// </summary>
    internal const string CorpusFolder = ".corpus";

    /// <summary>
    ///     The category and source of the DEMA repositories.
    /// </summary>
    internal const string Dema = "dema";

    /// <summary>
    ///     The category and source of every file that is neither in the corpus nor in a DEMA repository.
    /// </summary>
    internal const string Other = "other";

    /// <summary>
    ///     The characters that separate the segments of a path.
    /// </summary>
    private static readonly char[] Separators = ['/', '\\'];

    /// <summary>
    ///     Determines the group of a file.
    /// </summary>
    /// <param name="path">The full path of the file. Must not be null.</param>
    /// <param name="demaRoot">The full path of the DEMA root when the DEMA repositories are verified; otherwise <see langword="null"/>.</param>
    /// <returns>The group.</returns>
    public static CorpusGroup Of(string path, string? demaRoot)
    {
        ArgumentNullException.ThrowIfNull(path);

        // The folders between the corpus folder and the file name give the category and the source
        var segments = path.Split(Separators, StringSplitOptions.RemoveEmptyEntries);
        var corpus = Array.FindIndex(segments, static s => string.Equals(s, CorpusFolder, StringComparison.OrdinalIgnoreCase));
        if (corpus >= 0)
        {
            var folders = segments.Length - 1 - (corpus + 1);
            return folders switch
            {
                >= 2 => new CorpusGroup(segments[corpus + 1], $"{segments[corpus + 1]}/{segments[corpus + 2]}"),
                1 => new CorpusGroup(segments[corpus + 1], segments[corpus + 1]),
                _ => new CorpusGroup(Other, Other)
            };
        }

        return demaRoot is not null && IsBelow(path, demaRoot) ? new CorpusGroup(Dema, Dema) : new CorpusGroup(Other, Other);
    }

    /// <summary>
    ///     Determines whether a path lies below a directory.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <param name="directory">The directory.</param>
    /// <returns><see langword="true"/> when the path is inside the directory.</returns>
    private static bool IsBelow(string path, string directory)
    {
        var relative = Path.GetRelativePath(directory, path);
        return !relative.StartsWith("..", StringComparison.Ordinal) && !Path.IsPathRooted(relative);
    }
}
