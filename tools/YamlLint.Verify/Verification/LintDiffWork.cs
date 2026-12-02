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

using DemaConsulting.YamlLint.Linting;
using DemaConsulting.YamlLint.Verify.Checks;
using DemaConsulting.YamlLint.Verify.Python;

namespace DemaConsulting.YamlLint.Verify.Verification;

/// <summary>
///     The work of lint-diff for one file and configuration: lint with the library, look up what yamllint said, compare.
/// </summary>
/// <remarks>
///     The library lints the file itself (<see cref="YamlLinter.LintFilesAsync"/>), so decoding and every other
///     behavior is the product's. Python yamllint has already run on all files of the configuration; its results
///     are given to the constructor. Thread-safe.
/// </remarks>
internal sealed class LintDiffWork
{
    /// <summary>
    ///     The results of yamllint, for each configuration name the result of each file.
    /// </summary>
    private readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, TheirResult>> _theirs;

    /// <summary>
    ///     The ids of the rules that the library checks.
    /// </summary>
    private readonly IReadOnlySet<string> _implemented;

    /// <summary>
    ///     Initializes a new instance of the <see cref="LintDiffWork"/> class.
    /// </summary>
    /// <param name="theirs">The results of yamllint by configuration name and full file path. Must not be null.</param>
    /// <param name="implemented">The ids of the rules that the library checks. Must not be null.</param>
    public LintDiffWork(IReadOnlyDictionary<string, IReadOnlyDictionary<string, TheirResult>> theirs, IReadOnlySet<string> implemented)
    {
        ArgumentNullException.ThrowIfNull(theirs);
        ArgumentNullException.ThrowIfNull(implemented);
        _theirs = theirs;
        _implemented = implemented;
    }

    /// <summary>
    ///     Verifies one file under one configuration.
    /// </summary>
    /// <param name="path">The full path of the file. Must not be null.</param>
    /// <param name="config">The configuration. Must not be null.</param>
    /// <returns>The result.</returns>
    public async Task<PairResult> RunAsync(string path, ConfigChoice config)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(config);
        if (!_theirs.TryGetValue(config.Name, out var byFile) || !byFile.TryGetValue(path, out var theirs))
        {
            return PairRunner.Failure(path, config, FindingKind.TheirsCrash, "yamllint gave no result for the file");
        }

        if (!theirs.IsUsable)
        {
            var kind = theirs.TimedOut ? FindingKind.Timeout : FindingKind.TheirsCrash;
            return PairRunner.Failure(path, config, kind, theirs.Failure ?? "yamllint exceeded the time limit");
        }

        var request = new LintFilesRequest
        {
            Settings = config.Settings,
            Paths = [path],
            WorkingDirectory = Path.GetDirectoryName(path)
        };
        var ours = await YamlLinter.LintFilesAsync(request);
        if (ours.Failures.Count > 0)
        {
            return PairRunner.Failure(path, config, FindingKind.Unreadable, ours.Failures[0].Message);
        }

        return LintDiffChecker.Compare(path, config.Name, ours.Problems, theirs.Problems, _implemented);
    }
}
