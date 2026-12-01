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
using System.Diagnostics;
using DemaConsulting.YamlLint.Verify.Python;

namespace DemaConsulting.YamlLint.Verify.Verification;

/// <summary>
///     The totals of one run of the pair runner.
/// </summary>
/// <param name="Pairs">The result of every pair, ordered by path and configuration.</param>
/// <param name="Abandoned">The number of workers that exceeded the time limit and were left behind.</param>
/// <param name="Elapsed">The duration of the run.</param>
internal sealed record PairRun(IReadOnlyList<PairResult> Pairs, int Abandoned, TimeSpan Elapsed);

/// <summary>
///     Verifies every file under every configuration in parallel.
/// </summary>
/// <remarks>
///     <para>
///         The work items are the pairs of a file and a configuration. Each runs on a pool thread under a time
///         limit: a pair that exceeds it is recorded as a <see cref="FindingKind.Timeout"/> and the run goes on. A
///         runaway computation cannot be stopped from inside the process, so it keeps its thread until it ends; the
///         result counts such abandoned workers. An exception of the work is recorded as an
///         <see cref="FindingKind.OursCrash"/> and never stops the run.
///     </para>
///     <para>
///         Progress is written at most every 15 seconds. The suppressions are applied to every result. Nothing here
///         writes to a file.
///     </para>
/// </remarks>
internal sealed class PairRunner
{
    /// <summary>
    ///     The time between two progress lines.
    /// </summary>
    private static readonly TimeSpan ProgressInterval = TimeSpan.FromSeconds(15);

    /// <summary>
    ///     The degree of parallelism.
    /// </summary>
    private readonly int _jobs;

    /// <summary>
    ///     The time limit for one pair.
    /// </summary>
    private readonly TimeSpan _timeout;

    /// <summary>
    ///     Receives the progress lines, or <see langword="null"/> for none.
    /// </summary>
    private readonly TextWriter? _progress;

    /// <summary>
    ///     The suppressions that are applied to every result.
    /// </summary>
    private readonly SuppressionSet _suppressions;

    /// <summary>
    ///     The directory that paths are shown relative to.
    /// </summary>
    private readonly string _baseDirectory;

    /// <summary>
    ///     Serializes the progress lines.
    /// </summary>
    private readonly object _progressLock = new();

    /// <summary>
    ///     Initializes a new instance of the <see cref="PairRunner"/> class.
    /// </summary>
    /// <param name="jobs">The degree of parallelism, at least 1.</param>
    /// <param name="timeout">The time limit for one pair; must be positive.</param>
    /// <param name="suppressions">The suppressions to apply. Must not be null.</param>
    /// <param name="baseDirectory">The directory that paths are shown relative to. Must not be null.</param>
    /// <param name="progress">Receives the progress lines, or <see langword="null"/> for none.</param>
    public PairRunner(int jobs, TimeSpan timeout, SuppressionSet suppressions, string baseDirectory, TextWriter? progress = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(jobs, 1);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(timeout, TimeSpan.Zero);
        ArgumentNullException.ThrowIfNull(suppressions);
        ArgumentNullException.ThrowIfNull(baseDirectory);
        _jobs = jobs;
        _timeout = timeout;
        _suppressions = suppressions;
        _baseDirectory = baseDirectory;
        _progress = progress;
    }

    /// <summary>
    ///     Runs the work for every pair.
    /// </summary>
    /// <param name="files">The full paths of the files. Must not be null.</param>
    /// <param name="configs">The configurations, at least one. Must not be null.</param>
    /// <param name="work">Verifies one pair. Must not be null.</param>
    /// <returns>The results, ordered by path and configuration.</returns>
    public async Task<PairRun> RunAsync(IReadOnlyList<string> files, IReadOnlyList<ConfigChoice> configs, Func<string, ConfigChoice, Task<PairResult>> work)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(configs);
        ArgumentNullException.ThrowIfNull(work);
        ArgumentOutOfRangeException.ThrowIfZero(configs.Count);
        var clock = Stopwatch.StartNew();
        var results = new ConcurrentBag<PairResult>();
        var done = 0;
        var abandoned = 0;
        var total = (long)files.Count * configs.Count;
        var nextProgress = ProgressInterval;

        var items = files.SelectMany(file => configs.Select(config => (file, config)));
        await Parallel.ForEachAsync(items, new ParallelOptions { MaxDegreeOfParallelism = _jobs }, async (item, cancellation) =>
        {
            var (file, config) = item;
            PairResult result;
            try
            {
                result = await Task.Run(() => work(file, config), CancellationToken.None).WaitAsync(_timeout, cancellation);
            }
            catch (TimeoutException)
            {
                Interlocked.Increment(ref abandoned);
                result = Failure(file, config, FindingKind.Timeout, $"The verification took longer than {_timeout.TotalSeconds:0} seconds");
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                result = Failure(file, config, FindingKind.OursCrash, $"{ex.GetType().Name}: {ex.Message}");
            }

            results.Add(result.WithSuppressions(_suppressions, _baseDirectory));
            ReportProgress(Interlocked.Increment(ref done), total, results, clock, ref nextProgress);
        });

        var ordered = results
            .OrderBy(static r => r.Path, StringComparer.Ordinal)
            .ThenBy(static r => r.Config, StringComparer.Ordinal)
            .ToList();
        return new PairRun(ordered, abandoned, clock.Elapsed);
    }

    /// <summary>
    ///     Creates the result of a pair that did not complete.
    /// </summary>
    /// <param name="file">The file.</param>
    /// <param name="config">The configuration.</param>
    /// <param name="kind">The kind of finding.</param>
    /// <param name="detail">The evidence.</param>
    /// <returns>The incomplete result.</returns>
    internal static PairResult Failure(string file, ConfigChoice config, FindingKind kind, string detail) =>
        PairResult.Of(file, config.Name, PairBucket.Incomplete, [new Finding(file, config.Name, kind, string.Empty, 0, 0, detail)]);

    /// <summary>
    ///     Writes a progress line when the interval has passed.
    /// </summary>
    /// <param name="done">The number of pairs finished.</param>
    /// <param name="total">The number of pairs.</param>
    /// <param name="results">The results so far.</param>
    /// <param name="clock">The clock of the run.</param>
    /// <param name="nextProgress">The elapsed time at which the next line is due; moved forward when a line is written.</param>
    private void ReportProgress(int done, long total, ConcurrentBag<PairResult> results, Stopwatch clock, ref TimeSpan nextProgress)
    {
        if (_progress is null || clock.Elapsed < nextProgress)
        {
            return;
        }

        lock (_progressLock)
        {
            if (clock.Elapsed < nextProgress)
            {
                return;
            }

            nextProgress = clock.Elapsed + ProgressInterval;
            var failed = results.Count(static r => r.Failed);
            _progress.WriteLine($"[{clock.Elapsed:hh\\:mm\\:ss}] {done}/{total} pairs, {failed} with unexpected findings");
        }
    }
}
