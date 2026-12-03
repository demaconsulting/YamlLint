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

using DemaConsulting.YamlLint.Verify.Cli;

namespace DemaConsulting.YamlLint.Verify.Tests.Cli;

/// <summary>
///     Unit tests for <see cref="VerifyOptions"/>.
/// </summary>
public class VerifyOptionsTests
{
    /// <summary>
    ///     Validates that the mode and the paths are read and the defaults apply.
    /// </summary>
    [Fact]
    public void VerifyOptions_Parse_ModeAndPaths_AreReadWithDefaults()
    {
        // Arrange and act: parse the minimal command line
        var options = VerifyOptions.Parse(["lint-diff", ".corpus", "other"]);

        // Assert: the mode, the paths and the defaults
        Assert.Equal(VerifyMode.LintDiff, options.Mode);
        Assert.Equal([".corpus", "other"], options.Paths);
        Assert.Empty(options.Configs);
        Assert.Equal("python", options.Python);
        Assert.Equal(120, options.TimeoutSeconds);
        Assert.Equal(15, options.MaxListed);
        Assert.Equal(VerifyOptions.LibraryFixer, options.Fixer);
        Assert.False(options.Dema);
        Assert.Null(options.MaxFiles);
        Assert.Null(options.ReportPath);
        Assert.Null(options.SuppressionsFile);
    }

    /// <summary>
    ///     Validates that fix-check is a mode.
    /// </summary>
    [Fact]
    public void VerifyOptions_Parse_FixCheck_IsAMode()
    {
        // Arrange and act: parse
        var options = VerifyOptions.Parse(["fix-check", "x"]);

        // Assert: the mode
        Assert.Equal(VerifyMode.FixCheck, options.Mode);
    }

    /// <summary>
    ///     Validates that every option is read.
    /// </summary>
    [Fact]
    public void VerifyOptions_Parse_AllOptions_AreRead()
    {
        // Arrange and act: parse a command line that uses every option
        var options = VerifyOptions.Parse(
        [
            "fix-check", "dir", "--config", "default", "--config", "repo", "--python", "py3", "--suppressions", "s.json",
            "--only", "yaml-test-suite", "--only", "k8s", "--max-files", "50", "--dema", "--dema-root", "/dema",
            "--fixer", "identity", "--report", "r.md", "--jobs", "3", "--timeout", "9", "--max-listed", "4"
        ]);

        // Assert: every value
        Assert.Equal(["default", "repo"], options.Configs);
        Assert.Equal("py3", options.Python);
        Assert.Equal("s.json", options.SuppressionsFile);
        Assert.Equal(["yaml-test-suite", "k8s"], options.Only);
        Assert.Equal(50, options.MaxFiles);
        Assert.True(options.Dema);
        Assert.Equal("/dema", options.DemaRoot);
        Assert.Equal(VerifyOptions.IdentityFixer, options.Fixer);
        Assert.Equal("r.md", options.ReportPath);
        Assert.Equal(3, options.Jobs);
        Assert.Equal(9, options.TimeoutSeconds);
        Assert.Equal(4, options.MaxListed);
    }

    /// <summary>
    ///     Validates that help needs neither a mode nor paths.
    /// </summary>
    /// <param name="flag">The help flag.</param>
    [Theory]
    [InlineData("-h")]
    [InlineData("--help")]
    [InlineData("-?")]
    public void VerifyOptions_Parse_Help_NeedsNothingElse(string flag)
    {
        // Arrange and act: parse only the flag
        var options = VerifyOptions.Parse([flag]);

        // Assert: help is requested
        Assert.True(options.Help);
    }

    /// <summary>
    ///     Validates that the DEMA repositories can be the only input.
    /// </summary>
    [Fact]
    public void VerifyOptions_Parse_DemaWithoutPaths_IsAccepted()
    {
        // Arrange and act: parse
        var options = VerifyOptions.Parse(["lint-diff", "--dema"]);

        // Assert: no paths, DEMA on
        Assert.Empty(options.Paths);
        Assert.True(options.Dema);
    }

    /// <summary>
    ///     Validates that wrong command lines are rejected with a message that names the problem.
    /// </summary>
    /// <param name="arguments">The command line, separated by spaces.</param>
    /// <param name="message">Text the message must contain.</param>
    [Theory]
    [InlineData("", "mode is missing")]
    [InlineData("lint-diff", "No directory or file")]
    [InlineData("lint dir", "Unknown mode 'lint'")]
    [InlineData("lint-diff dir --bogus", "Unknown option '--bogus'")]
    [InlineData("lint-diff dir --config", "needs a value")]
    [InlineData("lint-diff dir --jobs 0", "positive whole number")]
    [InlineData("lint-diff dir --jobs x", "positive whole number")]
    [InlineData("lint-diff dir --jobs -2", "positive whole number")]
    [InlineData("lint-diff dir --timeout 0", "positive whole number")]
    [InlineData("lint-diff dir --max-files 0", "positive whole number")]
    [InlineData("lint-diff dir --max-listed 0", "positive whole number")]
    [InlineData("fix-check dir --fixer other", "Unknown fixer 'other'")]
    public void VerifyOptions_Parse_InvalidCommandLine_ThrowsUsageException(string arguments, string message)
    {
        // Arrange: the arguments
        var args = arguments.Length == 0 ? [] : arguments.Split(' ');

        // Act: parse
        var exception = Assert.Throws<UsageException>(() => VerifyOptions.Parse(args));

        // Assert: the message names the problem
        Assert.Contains(message, exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that a null argument list is rejected.
    /// </summary>
    [Fact]
    public void VerifyOptions_Parse_Null_Throws()
    {
        // Arrange, act and assert: null is not a command line
        Assert.Throws<ArgumentNullException>(() => VerifyOptions.Parse(null!));
    }

    /// <summary>
    ///     Validates that the usage text names both modes and the exit codes.
    /// </summary>
    [Fact]
    public void VerifyOptions_Usage_NamesModesAndExitCodes()
    {
        // Arrange and act and assert: the text
        Assert.Contains("lint-diff", VerifyOptions.Usage, StringComparison.Ordinal);
        Assert.Contains("fix-check", VerifyOptions.Usage, StringComparison.Ordinal);
        Assert.Contains("YamlFixerAdapter", VerifyOptions.Usage, StringComparison.Ordinal);
        Assert.Contains("--unsafe-fixes", VerifyOptions.Usage, StringComparison.Ordinal);
        Assert.Contains("Exit code: 0", VerifyOptions.Usage, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that the unsafe fixes of fix-check are off by default and on with the option.
    /// </summary>
    [Fact]
    public void VerifyOptions_Parse_UnsafeFixes_IsOffByDefault()
    {
        // Arrange and act: parse without and with the option
        var plain = VerifyOptions.Parse(["fix-check", "x"]);
        var withUnsafe = VerifyOptions.Parse(["fix-check", "x", "--unsafe-fixes"]);

        // Assert: only the second enables the unsafe fixes
        Assert.False(plain.UnsafeFixes);
        Assert.True(withUnsafe.UnsafeFixes);
    }
}
