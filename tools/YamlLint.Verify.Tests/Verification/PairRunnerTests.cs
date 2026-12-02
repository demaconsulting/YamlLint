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

using DemaConsulting.YamlLint.Configuration;
using DemaConsulting.YamlLint.Verify.Python;
using DemaConsulting.YamlLint.Verify.Verification;

namespace DemaConsulting.YamlLint.Verify.Tests.Verification;

/// <summary>
///     Unit tests for <see cref="PairRunner"/> and <see cref="GlobMatcher"/>.
/// </summary>
public class PairRunnerTests
{
    /// <summary>
    ///     A configuration for the tests.
    /// </summary>
    private static readonly ConfigChoice Config = new("default", YamlLintSettings.Default, ["-d", "default"]);

    /// <summary>
    ///     A second configuration for the tests.
    /// </summary>
    private static readonly ConfigChoice Other = new("relaxed", YamlLintSettings.Relaxed, ["-d", "relaxed"]);

    /// <summary>
    ///     Validates that every file and configuration is run once and the results are ordered.
    /// </summary>
    [Fact]
    public async Task PairRunner_RunAsync_EveryPair_RunsOnceInOrder()
    {
        // Arrange: three files, two configurations, work that records the pair
        var seen = new System.Collections.Concurrent.ConcurrentBag<string>();
        var runner = new PairRunner(4, TimeSpan.FromSeconds(30), SuppressionSet.Empty, "/");

        // Act: run
        var run = await runner.RunAsync(["/c.yaml", "/a.yaml", "/b.yaml"], [Config, Other], (file, config) =>
        {
            seen.Add($"{file}|{config.Name}");
            return Task.FromResult(PairResult.Of(file, config.Name, PairBucket.Normal, []));
        });

        // Assert: six pairs, each once, ordered by path then configuration
        Assert.Equal(6, seen.Count);
        Assert.Equal(6, seen.Distinct().Count());
        Assert.Equal(["/a.yaml|default", "/a.yaml|relaxed", "/b.yaml|default", "/b.yaml|relaxed", "/c.yaml|default", "/c.yaml|relaxed"], run.Pairs.Select(static p => $"{p.Path}|{p.Config}"));
        Assert.Equal(0, run.Abandoned);
    }

    /// <summary>
    ///     Validates that an exception of the work is a crash finding and the run goes on.
    /// </summary>
    [Fact]
    public async Task PairRunner_RunAsync_WorkThrows_IsRecordedAsACrash()
    {
        // Arrange: work that throws for one file
        var runner = new PairRunner(2, TimeSpan.FromSeconds(30), SuppressionSet.Empty, "/");

        // Act: run
        var run = await runner.RunAsync(["/bad.yaml", "/good.yaml"], [Config], (file, config) =>
            file == "/bad.yaml"
                ? throw new InvalidOperationException("boom")
                : Task.FromResult(PairResult.Of(file, config.Name, PairBucket.Normal, [])));

        // Assert: the bad file has a crash finding and the good file is untouched
        var bad = run.Pairs.Single(static p => p.Path == "/bad.yaml");
        Assert.Equal(FindingKind.OursCrash, Assert.Single(bad.Findings).Kind);
        Assert.Contains("boom", bad.Findings[0].Detail, StringComparison.Ordinal);
        Assert.Equal(PairBucket.Incomplete, bad.Bucket);
        Assert.False(run.Pairs.Single(static p => p.Path == "/good.yaml").Failed);
    }

    /// <summary>
    ///     Validates that work that exceeds the time limit is recorded as a timeout and counted as abandoned.
    /// </summary>
    [Fact]
    public async Task PairRunner_RunAsync_WorkExceedsTimeout_IsRecordedAsATimeout()
    {
        // Arrange: work that waits until the test releases it, and a short limit
        using var release = new ManualResetEventSlim(false);
        var runner = new PairRunner(1, TimeSpan.FromMilliseconds(200), SuppressionSet.Empty, "/");

        // Act: run
        var run = await runner.RunAsync(["/slow.yaml"], [Config], async (file, config) =>
        {
            await Task.Run(release.Wait);
            return PairResult.Of(file, config.Name, PairBucket.Normal, []);
        });
        release.Set();

        // Assert: a timeout finding and one abandoned worker
        Assert.Equal(FindingKind.Timeout, Assert.Single(Assert.Single(run.Pairs).Findings).Kind);
        Assert.Equal(1, run.Abandoned);
    }

    /// <summary>
    ///     Validates that the suppressions are applied to every result.
    /// </summary>
    [Fact]
    public async Task PairRunner_RunAsync_Suppressions_AreAppliedToResults()
    {
        // Arrange: work that finds a failure, and a suppression that covers it
        var suppressions = SuppressionSet.Parse("""{ "suppressions": [ { "kind": "ours-only", "path": "**/a.yaml", "reason": "intended" } ] }""", "s.json");
        var runner = new PairRunner(1, TimeSpan.FromSeconds(30), suppressions, Path.GetFullPath("/"));

        // Act: run
        var run = await runner.RunAsync([Path.GetFullPath("/x/a.yaml")], [Config], (file, config) =>
            Task.FromResult(PairResult.Of(file, config.Name, PairBucket.Normal, [new Finding(file, config.Name, FindingKind.OursOnly, "colons", 1, 1, "d")])));

        // Assert: suppressed, so the pair does not fail
        var finding = Assert.Single(Assert.Single(run.Pairs).Findings);
        Assert.Equal("intended", finding.SuppressionReason);
        Assert.False(run.Pairs[0].Failed);
    }

    /// <summary>
    ///     Validates that the constructor rejects invalid arguments.
    /// </summary>
    [Fact]
    public void PairRunner_Constructor_InvalidArguments_Throw()
    {
        // Arrange, act and assert: zero jobs, a zero timeout and null arguments are rejected
        Assert.Throws<ArgumentOutOfRangeException>(() => new PairRunner(0, TimeSpan.FromSeconds(1), SuppressionSet.Empty, "/"));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PairRunner(1, TimeSpan.Zero, SuppressionSet.Empty, "/"));
        Assert.Throws<ArgumentNullException>(() => new PairRunner(1, TimeSpan.FromSeconds(1), null!, "/"));
        Assert.Throws<ArgumentNullException>(() => new PairRunner(1, TimeSpan.FromSeconds(1), SuppressionSet.Empty, null!));
    }

    /// <summary>
    ///     Validates that a run without configurations is rejected.
    /// </summary>
    [Fact]
    public async Task PairRunner_RunAsync_NoConfigurations_Throws()
    {
        // Arrange: a runner
        var runner = new PairRunner(1, TimeSpan.FromSeconds(1), SuppressionSet.Empty, "/");

        // Act and assert: at least one configuration is needed
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => runner.RunAsync(["/a.yaml"], [], (f, c) => Task.FromResult(PairResult.Of(f, c.Name, PairBucket.Normal, []))));
    }

    /// <summary>
    ///     Validates the meaning of the glob wildcards.
    /// </summary>
    /// <param name="glob">The glob.</param>
    /// <param name="path">The path.</param>
    /// <param name="matches">Whether the glob matches the path.</param>
    [Theory]
    [InlineData("a/b.yaml", "a/b.yaml", true)]
    [InlineData("a/b.yaml", "A/B.YAML", true)]
    [InlineData("a/*.yaml", "a/b.yaml", true)]
    [InlineData("a/*.yaml", "a/c/b.yaml", false)]
    [InlineData("a/**", "a/c/b.yaml", true)]
    [InlineData("**/b.yaml", "b.yaml", true)]
    [InlineData("**/b.yaml", "a/c/b.yaml", true)]
    [InlineData("a/?.yaml", "a/b.yaml", true)]
    [InlineData("a/?.yaml", "a/bc.yaml", false)]
    [InlineData("a/b.yaml", "a/b-yaml", false)]
    [InlineData("a\\b.yaml", "a/b.yaml", true)]
    public void GlobMatcher_ToRegex_Wildcards_MatchAsDocumented(string glob, string path, bool matches)
    {
        // Arrange and act: match the glob against the path
        var result = GlobMatcher.ToRegex(glob).IsMatch(path);

        // Assert: as documented
        Assert.Equal(matches, result);
    }
}
