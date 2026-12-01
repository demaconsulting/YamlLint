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

namespace DemaConsulting.YamlLint.Verify.Verification;

/// <summary>
///     How a file was classified when it was verified with one configuration.
/// </summary>
internal enum PairBucket
{
    /// <summary>
    ///     A valid file that was verified in full.
    /// </summary>
    Normal,

    /// <summary>
    ///     lint-diff: a file that both linters call invalid YAML; compared separately.
    ///     fix-check: a file that is invalid YAML and was only checked for crashes.
    /// </summary>
    SyntaxError,

    /// <summary>
    ///     The verification did not complete: a crash, a timeout or an unreadable file.
    /// </summary>
    Incomplete
}

/// <summary>
///     The result of verifying one file with one configuration.
/// </summary>
/// <param name="Path">The full path of the file.</param>
/// <param name="Config">The name of the configuration.</param>
/// <param name="Bucket">How the file was classified.</param>
/// <param name="Findings">The findings, failures and informational ones, in a stable order.</param>
/// <param name="Matches">lint-diff: for each rule, the number of problems both linters report (only valid files).</param>
/// <param name="NotImplemented">lint-diff: for each rule that the library does not check, the number of problems yamllint reports.</param>
internal sealed record PairResult(
    string Path,
    string Config,
    PairBucket Bucket,
    IReadOnlyList<Finding> Findings,
    IReadOnlyDictionary<string, int> Matches,
    IReadOnlyDictionary<string, int> NotImplemented)
{
    /// <summary>
    ///     Gets a value indicating whether at least one finding fails the run (not suppressed).
    /// </summary>
    public bool Failed => Findings.Any(static f => f.IsUnexpected);

    /// <summary>
    ///     Creates a result that has no findings and nothing counted.
    /// </summary>
    /// <param name="path">The full path of the file.</param>
    /// <param name="config">The name of the configuration.</param>
    /// <param name="bucket">The bucket.</param>
    /// <param name="findings">The findings.</param>
    /// <returns>The result.</returns>
    public static PairResult Of(string path, string config, PairBucket bucket, IReadOnlyList<Finding> findings) =>
        new(path, config, bucket, findings, new Dictionary<string, int>(), new Dictionary<string, int>());

    /// <summary>
    ///     Applies the suppressions: a failure that one covers keeps its place but carries the reason.
    /// </summary>
    /// <param name="suppressions">The suppressions. Must not be null.</param>
    /// <param name="baseDirectory">The directory that file paths are shown relative to. Must not be null.</param>
    /// <returns>The result with the suppressed findings marked.</returns>
    public PairResult WithSuppressions(SuppressionSet suppressions, string baseDirectory)
    {
        ArgumentNullException.ThrowIfNull(suppressions);
        ArgumentNullException.ThrowIfNull(baseDirectory);
        if (suppressions.IsEmpty || Findings.Count == 0)
        {
            return this;
        }

        var display = Reporting.DisplayPath.Of(Path, baseDirectory);
        return this with { Findings = [.. Findings.Select(finding => suppressions.Apply(finding, display))] };
    }
}
