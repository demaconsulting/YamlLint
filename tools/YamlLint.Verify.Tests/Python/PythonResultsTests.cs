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

using DemaConsulting.YamlLint.Verify.Python;

namespace DemaConsulting.YamlLint.Verify.Tests.Python;

/// <summary>
///     Unit tests for the decisions of <see cref="PythonYamllint"/> and the answer reader of <see cref="PyYamlLoader"/>.
/// </summary>
/// <remarks>
///     No test starts Python: the process result is given as data.
/// </remarks>
public class PythonResultsTests
{
    /// <summary>
    ///     Validates that exit codes 0 and 1 with parsable output are a usable result.
    /// </summary>
    /// <param name="exitCode">The exit code.</param>
    /// <param name="output">The output.</param>
    [Theory]
    [InlineData(0, "")]
    [InlineData(1, "f.yaml:1:1: [error] x (syntax)\n")]
    public void PythonYamllint_Classify_ExitCodeZeroOrOne_IsUsable(int exitCode, string output)
    {
        // Arrange: a normal run
        var run = new ProcessResult(exitCode, output, string.Empty, false);

        // Act: classify it
        var failure = PythonYamllint.Classify(run, out var problems);

        // Assert: no failure and the problems are parsed
        Assert.Null(failure);
        Assert.Equal(output.Length > 0 ? 1 : 0, problems.Count);
    }

    /// <summary>
    ///     Validates that a traceback on the standard error is a crash even with a normal exit code.
    /// </summary>
    [Fact]
    public void PythonYamllint_Classify_Traceback_IsACrash()
    {
        // Arrange: exit code 1 with a traceback
        var run = new ProcessResult(1, "f.yaml:1:1: [error] x (syntax)\n", "Traceback (most recent call last):\n  boom", false);

        // Act: classify it
        var failure = PythonYamllint.Classify(run, out _);

        // Assert: a crash with the traceback in the message
        Assert.NotNull(failure);
        Assert.Contains("crashed", failure, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that an unexpected exit code is a crash.
    /// </summary>
    [Fact]
    public void PythonYamllint_Classify_ExitCodeTwo_IsACrash()
    {
        // Arrange: an exit code that yamllint does not use without --strict
        var run = new ProcessResult(2, string.Empty, "usage: yamllint", false);

        // Act: classify it
        var failure = PythonYamllint.Classify(run, out _);

        // Assert: a crash
        Assert.NotNull(failure);
    }

    /// <summary>
    ///     Validates that a timeout is reported as exceeding the limit.
    /// </summary>
    [Fact]
    public void PythonYamllint_Classify_TimedOut_ReportsTheLimit()
    {
        // Arrange: a run that was stopped
        var run = new ProcessResult(-1, string.Empty, string.Empty, true);

        // Act: classify it
        var failure = PythonYamllint.Classify(run, out _);

        // Assert: the reason names the time limit
        Assert.Contains("time limit", failure, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that a process that could not be started is reported with the reason.
    /// </summary>
    [Fact]
    public void PythonYamllint_Classify_NotStarted_ReportsTheReason()
    {
        // Arrange: Python that does not exist
        var run = new ProcessResult(-1, string.Empty, "no such file", false, Started: false);

        // Act: classify it
        var failure = PythonYamllint.Classify(run, out _);

        // Assert: the reason is in the message
        Assert.Contains("no such file", failure, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that output that is not parsable is a failure.
    /// </summary>
    [Fact]
    public void PythonYamllint_Classify_UnparsableOutput_IsAFailure()
    {
        // Arrange: a banner instead of problems
        var run = new ProcessResult(0, "hello\n", string.Empty, false);

        // Act: classify it
        var failure = PythonYamllint.Classify(run, out _);

        // Assert: a failure that quotes the line
        Assert.Contains("hello", failure, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that exit code 1 without any problem is a failure.
    /// </summary>
    [Fact]
    public void PythonYamllint_Classify_ExitOneWithoutProblem_IsAFailure()
    {
        // Arrange: a failure exit code with an empty output
        var run = new ProcessResult(1, string.Empty, "cannot decode", false);

        // Act: classify it
        var failure = PythonYamllint.Classify(run, out _);

        // Assert: a failure
        Assert.Contains("cannot decode", failure, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that the result of a failed run is not usable.
    /// </summary>
    /// <param name="failure">The failure, or null.</param>
    /// <param name="timedOut">Whether the run timed out.</param>
    /// <param name="usable">The expected value.</param>
    [Theory]
    [InlineData(null, false, true)]
    [InlineData("crash", false, false)]
    [InlineData(null, true, false)]
    public void TheirResult_IsUsable_DependsOnFailureAndTimeout(string? failure, bool timedOut, bool usable)
    {
        // Arrange: a result
        var result = new TheirResult([], failure, timedOut);

        // Act and assert: usable only without failure and timeout
        Assert.Equal(usable, result.IsUsable);
    }

    /// <summary>
    ///     Validates that the answer of PyYAML is read into loads.
    /// </summary>
    [Fact]
    public void PyYamlLoader_Parse_ValidAnswer_ReadsLoadedAndFailed()
    {
        // Arrange: one text that loaded and one that did not
        const string answer = "[{\"ok\": true, \"data\": \"[1]\"}, {\"ok\": false, \"error\": \"ScannerError: bad\"}]";

        // Act: read it
        var loads = PyYamlLoader.Parse(answer, 2);

        // Assert: both are read
        Assert.Equal(new PyYamlLoad(true, "[1]", null), loads[0]);
        Assert.Equal(new PyYamlLoad(false, null, "ScannerError: bad"), loads[1]);
    }

    /// <summary>
    ///     Validates that a wrong number of answers is rejected.
    /// </summary>
    [Fact]
    public void PyYamlLoader_Parse_WrongCount_Throws()
    {
        // Arrange: one answer for two texts
        const string answer = "[{\"ok\": true, \"data\": \"x\"}]";

        // Act and assert: rejected
        Assert.Throws<InvalidOperationException>(() => PyYamlLoader.Parse(answer, 2));
    }

    /// <summary>
    ///     Validates that an answer that is not JSON is rejected.
    /// </summary>
    [Fact]
    public void PyYamlLoader_Parse_NotJson_Throws()
    {
        // Arrange and act and assert: a traceback instead of JSON
        Assert.Throws<InvalidOperationException>(() => PyYamlLoader.Parse("Traceback", 1));
    }

    /// <summary>
    ///     Validates that an answer without the expected fields is rejected.
    /// </summary>
    [Fact]
    public void PyYamlLoader_Parse_MissingFields_Throws()
    {
        // Arrange and act and assert: an object without ok
        Assert.Throws<InvalidOperationException>(() => PyYamlLoader.Parse("[{}]", 1));
    }
}
