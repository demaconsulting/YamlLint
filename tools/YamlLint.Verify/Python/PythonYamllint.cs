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

using System.Collections.Concurrent;

namespace DemaConsulting.YamlLint.Verify.Python;

/// <summary>
///     Runs <c>python -m yamllint -f parsable</c> on batches of files.
/// </summary>
/// <remarks>
///     <para>
///         Files go to yamllint in batches, because starting Python costs more than linting a file. A batch that
///         crashes, prints something that is not parsable output or exceeds the time limit is run again file by
///         file, so that one bad file only marks itself.
///     </para>
///     <para>
///         Explicitly named files are never ignored by yamllint, and the verifier strips the ignore patterns on its
///         own side, so both sides lint every file. Thread-safe.
///     </para>
/// </remarks>
internal sealed class PythonYamllint : ITheirLinter
{
    /// <summary>
    ///     The number of files given to one yamllint process.
    /// </summary>
    private const int BatchSize = 20;

    /// <summary>
    ///     The Python interpreter.
    /// </summary>
    private readonly string _python;

    /// <summary>
    ///     Initializes a new instance of the <see cref="PythonYamllint"/> class.
    /// </summary>
    /// <param name="python">The Python interpreter. Must not be null.</param>
    public PythonYamllint(string python)
    {
        ArgumentNullException.ThrowIfNull(python);
        _python = python;
    }

    /// <inheritdoc />
    public async Task<(bool Available, string Description)> PreflightAsync()
    {
        var result = await ProcessRunner.RunAsync(_python, ["-m", "yamllint", "--version"], null, null, TimeSpan.FromSeconds(60));
        if (!result.Started)
        {
            return (false, $"Python '{_python}' cannot be started: {result.StdErr}");
        }

        if (result.TimedOut || result.ExitCode != 0)
        {
            return (false, $"'{_python} -m yamllint --version' failed ({result.ExitCode}): {Shorten(result.StdErr)}");
        }

        return (true, result.StdOut.Trim());
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<string, TheirResult>> LintAsync(ConfigChoice config, IReadOnlyList<string> files, int jobs, TimeSpan timeout)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(files);
        var results = new ConcurrentDictionary<string, TheirResult>(StringComparer.OrdinalIgnoreCase);
        var batches = files.Chunk(BatchSize).ToList();
        await Parallel.ForEachAsync(batches, new ParallelOptions { MaxDegreeOfParallelism = jobs }, async (batch, _) =>
        {
            var batchResults = await RunBatchAsync(config, batch, timeout);
            if (batchResults is null)
            {
                // The batch as a whole did not work: every file on its own
                foreach (var file in batch)
                {
                    var single = await RunBatchAsync(config, [file], timeout)
                        ?? new Dictionary<string, TheirResult> { [file] = new TheirResult([], "yamllint failed on this file", false) };
                    results[file] = single[file];
                }

                return;
            }

            foreach (var pair in batchResults)
            {
                results[pair.Key] = pair.Value;
            }
        });

        return results;
    }

    /// <summary>
    ///     Runs yamllint on one batch.
    /// </summary>
    /// <param name="config">The configuration.</param>
    /// <param name="batch">The full paths.</param>
    /// <param name="timeout">The time limit.</param>
    /// <returns>The result per file, or <see langword="null"/> when a batch of several files failed as a whole. A single file always gets a result.</returns>
    private async Task<Dictionary<string, TheirResult>?> RunBatchAsync(ConfigChoice config, string[] batch, TimeSpan timeout)
    {
        var arguments = new List<string> { "-m", "yamllint", "-f", "parsable" };
        arguments.AddRange(config.PythonArguments);
        arguments.Add("--");
        arguments.AddRange(batch);
        var run = await ProcessRunner.RunAsync(_python, arguments, null, config.PythonWorkingDirectory, timeout);

        var results = new Dictionary<string, TheirResult>(StringComparer.OrdinalIgnoreCase);
        var failure = Classify(run, out var problems);
        if (failure is not null)
        {
            if (batch.Length > 1)
            {
                return null;
            }

            results[batch[0]] = new TheirResult([], failure, run.TimedOut);
            return results;
        }

        // Assign the problems to their files by the path as yamllint printed it
        var byFile = problems.ToLookup(static p => p.Path, StringComparer.OrdinalIgnoreCase);
        foreach (var file in batch)
        {
            results[file] = new TheirResult([.. byFile[file]], null, false);
        }

        var unknown = problems.Where(p => !results.ContainsKey(p.Path)).ToList();
        if (unknown.Count > 0)
        {
            return batch.Length > 1
                ? null
                : new Dictionary<string, TheirResult> { [batch[0]] = new TheirResult([], $"yamllint reported the unexpected path '{unknown[0].Path}'", false) };
        }

        return results;
    }

    /// <summary>
    ///     Decides whether a yamllint run worked and parses its problems.
    /// </summary>
    /// <param name="run">The process result.</param>
    /// <param name="problems">Receives the problems of a run that worked.</param>
    /// <returns>The reason the run did not work, or <see langword="null"/>.</returns>
    internal static string? Classify(ProcessResult run, out IReadOnlyList<TheirProblem> problems)
    {
        ArgumentNullException.ThrowIfNull(run);
        problems = [];
        if (!run.Started)
        {
            return $"Python could not be started: {run.StdErr}";
        }

        if (run.TimedOut)
        {
            return "yamllint exceeded the time limit";
        }

        // yamllint exits with 0 (no error) or 1 (errors); anything else, or a traceback, is a crash
        if ((run.ExitCode is not (0 or 1)) || run.StdErr.Contains("Traceback", StringComparison.Ordinal))
        {
            return $"yamllint crashed (exit code {run.ExitCode}): {Shorten(run.StdErr)}";
        }

        problems = ParsableOutput.Parse(run.StdOut, out var stray);
        if (stray.Count > 0)
        {
            return $"yamllint printed output that is not parsable: {Shorten(stray[0])}";
        }

        if (run.ExitCode == 1 && problems.Count == 0)
        {
            return $"yamllint failed without a problem: {Shorten(run.StdErr)}";
        }

        return null;
    }

    /// <summary>
    ///     Shortens a text for a message.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The text on one line, at most 300 characters.</returns>
    private static string Shorten(string text)
    {
        var line = text.Trim().Replace("\r", string.Empty, StringComparison.Ordinal).Replace('\n', ' ');
        return line.Length <= 300 ? line : line[^300..];
    }
}
