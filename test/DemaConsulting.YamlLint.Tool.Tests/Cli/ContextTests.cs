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

using DemaConsulting.YamlLint.Tool.Cli;
using DemaConsulting.YamlLint.Tool.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tool.Tests;

/// <summary>
///     Unit tests for the Context class.
/// </summary>
[Collection("Sequential")]
public class ContextTests
{
    /// <summary>
    ///     An environment in which no variable is set, so the tests do not depend on the environment of the process
    ///     (a run under GitHub Actions sets <c>GITHUB_ACTIONS</c>).
    /// </summary>
    private static readonly Func<string, string?> NotUnderGitHubActions = _ => null;

    /// <summary>
    ///     Test creating a context with no arguments.
    /// </summary>
    [Fact]
    public void Context_Create_NoArguments_ReturnsDefaultContext()
    {
        // Act: execute the operation being tested
        using var context = Context.Create([], NotUnderGitHubActions);

        // Assert: verify expected behavior
        Assert.False(context.Version);
        Assert.False(context.Help);
        Assert.False(context.Silent);
        Assert.False(context.Validate);
        Assert.Null(context.ResultsFile);
        Assert.Equal(1, context.HeadingDepth);
        Assert.Empty(context.Paths);
        Assert.Null(context.ConfigFile);
        Assert.Null(context.ConfigData);
        Assert.Equal(OutputFormat.Standard, context.Format);
        Assert.False(context.Strict);
        Assert.False(context.NoWarnings);
        Assert.False(context.ListFiles);
        Assert.False(context.Fix);
        Assert.False(context.DryRun);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the version flag.
    /// </summary>
    [Fact]
    public void Context_Create_VersionFlag_SetsVersionTrue()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--version"]);

        // Assert: verify expected behavior
        Assert.True(context.Version);
        Assert.False(context.Help);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the short version flag.
    /// </summary>
    [Fact]
    public void Context_Create_ShortVersionFlag_SetsVersionTrue()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["-v"]);

        // Assert: verify expected behavior
        Assert.True(context.Version);
        Assert.False(context.Help);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the help flag.
    /// </summary>
    [Fact]
    public void Context_Create_HelpFlag_SetsHelpTrue()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--help"]);

        // Assert: verify expected behavior
        Assert.False(context.Version);
        Assert.True(context.Help);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the short help flag -h.
    /// </summary>
    [Fact]
    public void Context_Create_ShortHelpFlag_H_SetsHelpTrue()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["-h"]);

        // Assert: verify expected behavior
        Assert.False(context.Version);
        Assert.True(context.Help);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the short help flag -?.
    /// </summary>
    [Fact]
    public void Context_Create_ShortHelpFlag_Question_SetsHelpTrue()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["-?"]);

        // Assert: verify expected behavior
        Assert.False(context.Version);
        Assert.True(context.Help);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the silent flag.
    /// </summary>
    [Fact]
    public void Context_Create_SilentFlag_SetsSilentTrue()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--silent"]);

        // Assert: verify expected behavior
        Assert.True(context.Silent);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the validate flag.
    /// </summary>
    [Fact]
    public void Context_Create_ValidateFlag_SetsValidateTrue()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--validate"]);

        // Assert: verify expected behavior
        Assert.True(context.Validate);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the results flag.
    /// </summary>
    [Fact]
    public void Context_Create_ResultsFlag_SetsResultsFile()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--results", "test.trx"]);

        // Assert: verify expected behavior
        Assert.Equal("test.trx", context.ResultsFile);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the log flag.
    /// </summary>
    [Fact]
    public void Context_Create_LogFlag_OpensLogFile()
    {
        // Arrange: setup test conditions
        var logFile = Path.GetTempFileName();
        try
        {
            // Act: execute the operation being tested
            using (var context = Context.Create(["--log", logFile]))
            {
                context.WriteLine("Test message");
                Assert.Equal(0, context.ExitCode);
            }

            // Assert: verify expected behavior
            // Verify log file was written
            Assert.True(File.Exists(logFile));
            var logContent = File.ReadAllText(logFile);
            Assert.Contains("Test message", logContent);
        }
        finally
        {
            if (File.Exists(logFile))
            {
                File.Delete(logFile);
            }
        }
    }

    /// <summary>
    ///     Test creating a context with an unknown argument throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_UnknownArgument_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--unknown"]));
        Assert.Contains("Unsupported argument", exception.Message);
    }

    /// <summary>
    ///     Test creating a context with --log flag but no value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_LogFlag_WithoutValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--log"]));
        Assert.Contains("--log", exception.Message);
    }

    /// <summary>
    ///     Test creating a context with --results flag but no value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_ResultsFlag_WithoutValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--results"]));
        Assert.Contains("--results", exception.Message);
    }

    /// <summary>
    ///     Test creating a context with the --result alias flag (legacy alias for --results).
    /// </summary>
    [Fact]
    public void Context_Create_ResultAliasFlag_SetsResultsFile()
    {
        // Act: execute the operation using the legacy --result alias
        using var context = Context.Create(["--result", "test.trx"]);

        // Assert: verify --result sets ResultsFile identically to --results
        Assert.Equal("test.trx", context.ResultsFile);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with --result flag but no value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_ResultAliasFlag_WithoutValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--result"]));
        Assert.Contains("--result", exception.Message);
    }

    /// <summary>
    ///     Test creating a context with the depth flag.
    /// </summary>
    [Fact]
    public void Context_Create_DepthFlag_SetsHeadingDepth()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--depth", "3"]);

        // Assert: verify expected behavior
        Assert.Equal(3, context.HeadingDepth);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with no depth flag returns default heading depth of 1.
    /// </summary>
    [Fact]
    public void Context_Create_NoDepthFlag_ReturnsDefaultHeadingDepth()
    {
        // Act: execute the operation being tested
        using var context = Context.Create([]);

        // Assert: verify default depth is 1
        Assert.Equal(1, context.HeadingDepth);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with --depth flag but no value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_DepthFlag_WithoutValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--depth"]));
        Assert.Contains("--depth", exception.Message);
    }

    /// <summary>
    ///     Test creating a context with --depth flag and non-integer value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_DepthFlag_NonIntegerValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--depth", "abc"]));
        Assert.Contains("--depth", exception.Message);
    }

    /// <summary>
    ///     Test creating a context with --depth flag and zero value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_DepthFlag_ZeroValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--depth", "0"]));
        Assert.Contains("--depth", exception.Message);
    }

    /// <summary>
    ///     Test creating a context with --depth flag and value exceeding maximum throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_DepthFlag_ExceedsMaxValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--depth", "7"]));
        Assert.Contains("--depth", exception.Message);
    }

    /// <summary>
    ///     Test WriteLine writes to console output when not silent.
    /// </summary>
    [Fact]
    public void Context_WriteLine_NotSilent_WritesToConsole()
    {
        // Arrange: setup test conditions
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create([]);

            // Act: execute the operation being tested
            context.WriteLine("Test message");

            // Assert: verify expected behavior
            var output = outWriter.ToString();
            Assert.Contains("Test message", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test WriteLine does not write to console when silent.
    /// </summary>
    [Fact]
    public void Context_WriteLine_Silent_DoesNotWriteToConsole()
    {
        // Arrange: setup test conditions
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["--silent"]);

            // Act: execute the operation being tested
            context.WriteLine("Test message");

            // Assert: verify expected behavior
            var output = outWriter.ToString();
            Assert.DoesNotContain("Test message", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test WriteError does not write to console when silent.
    /// </summary>
    [Fact]
    public void Context_WriteError_Silent_DoesNotWriteToConsole()
    {
        // Arrange: setup test conditions
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);
            using var context = Context.Create(["--silent"]);

            // Act: execute the operation being tested
            context.WriteError("Test error message");

            // Assert - error output should be suppressed in silent mode
            var output = errWriter.ToString();
            Assert.DoesNotContain("Test error message", output);
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test WriteError sets exit code to 1.
    /// </summary>
    [Fact]
    public void Context_WriteError_SetsErrorExitCode()
    {
        // Arrange: setup test conditions
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);
            using var context = Context.Create([]);

            // Act: execute the operation being tested
            context.WriteError("Test error message");

            // Assert: verify expected behavior
            Assert.Equal(1, context.ExitCode);
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test WriteError writes message to console when not silent.
    /// </summary>
    [Fact]
    public void Context_WriteError_NotSilent_WritesToConsole()
    {
        // Arrange: setup test conditions
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);
            using var context = Context.Create([]);

            // Act: execute the operation being tested
            context.WriteError("Test error message");

            // Assert: verify expected behavior
            var output = errWriter.ToString();
            Assert.Contains("Test error message", output);
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test WriteError writes message to log file when logging is enabled.
    /// </summary>
    [Fact]
    public void Context_WriteError_WritesToLogFile()
    {
        // Arrange: setup test conditions
        var logFile = Path.GetTempFileName();
        try
        {
            // Act - use silent to avoid console output; verify the error still goes to the log
            using (var context = Context.Create(["--silent", "--log", logFile]))
            {
                context.WriteError("Test error in log");
                Assert.Equal(1, context.ExitCode);
            }

            // Assert - log file should contain the error message
            Assert.True(File.Exists(logFile));
            var logContent = File.ReadAllText(logFile);
            Assert.Contains("Test error in log", logContent);
        }
        finally
        {
            if (File.Exists(logFile))
            {
                File.Delete(logFile);
            }
        }
    }

    /// <summary>
    ///     Test creating a context with --log flag pointing to an invalid path throws InvalidOperationException.
    /// </summary>
    [Fact]
    public void Context_Create_LogFlag_InvalidPath_ThrowsInvalidOperationException()
    {
        // Arrange: a path that cannot be opened as a file (directory or invalid characters)
        // Use a directory path so it cannot be opened as a file
        var invalidLogPath = Path.GetTempPath(); // temp directory itself, not a file

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => Context.Create(["--log", invalidLogPath]));
    }

    /// <summary>
    ///     Test creating a context with a log file in a folder that does not exist creates the folder and the log.
    /// </summary>
    [Fact]
    public void Context_Create_LogFlag_MissingFolder_CreatesLogFile()
    {
        // Arrange: a log path two levels below a folder that does not exist
        var missing = Path.Combine(Path.GetTempPath(), $"context_test_{Guid.NewGuid()}");
        var logFile = Path.Combine(missing, "logs", "tool.log");
        try
        {
            // Act: create the context and write one line
            using (var context = Context.Create(["--log", logFile]))
            {
                context.WriteLine("Test message");
            }

            // Assert: the folder and the log file exist and the log holds the line
            Assert.Contains("Test message", File.ReadAllText(logFile));
        }
        finally
        {
            if (Directory.Exists(missing))
            {
                Directory.Delete(missing, recursive: true);
            }
        }
    }

    /// <summary>
    ///     Test creating a context with a log file whose folder cannot be created throws InvalidOperationException.
    /// </summary>
    [Fact]
    public void Context_Create_LogFlag_FolderCannotBeCreated_ThrowsInvalidOperationException()
    {
        // Arrange: a file that stands where the folder of the log file must be
        var blockingFile = Path.Combine(Path.GetTempPath(), $"context_test_{Guid.NewGuid()}.txt");
        File.WriteAllText(blockingFile, "not a folder");
        try
        {
            // Act & Assert: the failure is wrapped with the name of the log file
            var exception = Assert.Throws<InvalidOperationException>(
                () => Context.Create(["--log", Path.Combine(blockingFile, "tool.log")]));
            Assert.StartsWith("Failed to open log file", exception.Message);
        }
        finally
        {
            File.Delete(blockingFile);
        }
    }

    /// <summary>
    ///     Test creating a context with positional arguments collects them as paths in order.
    /// </summary>
    [Fact]
    public void Context_Create_PathArguments_SetsPathsInOrder()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["src", "--strict", "docs/a.yaml", "."]);

        // Assert: options are not paths, and the paths keep their order
        Assert.Equal(["src", "docs/a.yaml", "."], context.Paths);
        Assert.True(context.Strict);
    }

    /// <summary>
    ///     Test that every argument after a double dash is a path, even when it looks like an option.
    /// </summary>
    [Fact]
    public void Context_Create_ArgumentsAfterDoubleDash_AreTreatedAsPaths()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--strict", "--", "--odd-name.yaml", "-s"]);

        // Assert: only the argument before the double dash was an option
        Assert.True(context.Strict);
        Assert.Equal(["--odd-name.yaml", "-s"], context.Paths);
    }

    /// <summary>
    ///     Test that a lone dash, which would mean standard input, is not supported.
    /// </summary>
    [Fact]
    public void Context_Create_LoneDash_ThrowsArgumentException()
    {
        // Act & Assert: standard input is not supported
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["-"]));
        Assert.Contains("Unsupported argument '-'", exception.Message);
    }

    /// <summary>
    ///     Test that the configuration file options set the configuration file.
    /// </summary>
    /// <param name="option">The option spelling.</param>
    [Theory]
    [InlineData("-c")]
    [InlineData("--config")]
    public void Context_Create_ConfigFlag_SetsConfigFile(string option)
    {
        // Act: execute the operation being tested
        using var context = Context.Create([option, "my.yamllint"]);

        // Assert: the file is set, and the data is not
        Assert.Equal("my.yamllint", context.ConfigFile);
        Assert.Null(context.ConfigData);
    }

    /// <summary>
    ///     Test that the configuration data options set the configuration data.
    /// </summary>
    /// <param name="option">The option spelling.</param>
    [Theory]
    [InlineData("-d")]
    [InlineData("--config-data")]
    public void Context_Create_ConfigDataFlag_SetsConfigData(string option)
    {
        // Act: execute the operation being tested
        using var context = Context.Create([option, "{extends: relaxed}"]);

        // Assert: the data is set, and the file is not
        Assert.Equal("{extends: relaxed}", context.ConfigData);
        Assert.Null(context.ConfigFile);
    }

    /// <summary>
    ///     Test that a usage error message carries no parameter-name suffix.
    /// </summary>
    [Fact]
    public void Context_Create_UsageError_MessageHasNoParameterSuffix()
    {
        // Act
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["-c", "a.yaml", "-d", "relaxed"]));

        // Assert: the message is the plain text, without "(Parameter 'args')"
        Assert.Equal("--config and --config-data cannot be used together", exception.Message);
    }

    /// <summary>
    ///     Test that the configuration file and the configuration data cannot both be given.
    /// </summary>
    [Fact]
    public void Context_Create_ConfigAndConfigData_ThrowsArgumentException()
    {
        // Act & Assert: the two are exclusive, in either order
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["-c", "a.yaml", "-d", "relaxed"]));
        Assert.Contains("cannot be used together", exception.Message);
        Assert.Throws<ArgumentException>(() => Context.Create(["-d", "relaxed", "--config", "a.yaml"]));
    }

    /// <summary>
    ///     Test that the options with a value require the value.
    /// </summary>
    /// <param name="option">The option spelling.</param>
    [Theory]
    [InlineData("-c")]
    [InlineData("--config")]
    [InlineData("-d")]
    [InlineData("--config-data")]
    [InlineData("-f")]
    [InlineData("--format")]
    public void Context_Create_OptionWithValue_WithoutValue_ThrowsArgumentException(string option)
    {
        // Act & Assert: the option is the last argument
        var exception = Assert.Throws<ArgumentException>(() => Context.Create([option]));
        Assert.Contains($"{option} requires", exception.Message);
    }

    /// <summary>
    ///     Test that each format name selects its format, whatever the case.
    /// </summary>
    /// <param name="option">The option spelling.</param>
    /// <param name="value">The format name.</param>
    /// <param name="expected">The expected format.</param>
    [Theory]
    [InlineData("-f", "standard", "Standard")]
    [InlineData("--format", "parsable", "Parsable")]
    [InlineData("-f", "github", "GitHub")]
    [InlineData("--format", "json", "Json")]
    [InlineData("-f", "JSON", "Json")]
    public void Context_Create_FormatFlag_SetsFormat(string option, string value, string expected)
    {
        // Act: execute the operation being tested
        using var context = Context.Create([option, value]);

        // Assert: the format is the one named
        Assert.Equal(expected, context.Format.ToString());
    }

    /// <summary>
    ///     Test that an unknown format is rejected with a message that names the formats.
    /// </summary>
    [Fact]
    public void Context_Create_FormatFlag_UnknownFormat_ThrowsArgumentExceptionListingFormats()
    {
        // Act & Assert: the message names the value and the four formats
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--format", "xml"]));
        Assert.Contains("'xml'", exception.Message);
        Assert.Contains("auto, standard, parsable, github, or json", exception.Message);
    }

    /// <summary>
    ///     Test that the format auto, given or by default, is the github format when GITHUB_ACTIONS is true.
    /// </summary>
    /// <param name="value">The value of GITHUB_ACTIONS.</param>
    /// <param name="option">The option spelling, or <see langword="null"/> for none.</param>
    [Theory]
    [InlineData("true", null)]
    [InlineData("True", null)]
    [InlineData("true", "auto")]
    [InlineData("TRUE", "AUTO")]
    public void Context_Create_AutoFormat_UnderGitHubActions_IsGitHub(string value, string? option)
    {
        // Arrange: an environment that reports GitHub Actions
        string[] args = option is null ? [] : ["-f", option];

        // Act: create the context with the injected environment
        using var context = Context.Create(args, name => name == "GITHUB_ACTIONS" ? value : null);

        // Assert: the annotation format is chosen
        Assert.Equal(OutputFormat.GitHub, context.Format);
    }

    /// <summary>
    ///     Test that the format auto, given or by default, is the standard format outside GitHub Actions.
    /// </summary>
    /// <param name="value">The value of GITHUB_ACTIONS, or <see langword="null"/> when not set.</param>
    /// <param name="option">The option spelling, or <see langword="null"/> for none.</param>
    [Theory]
    [InlineData(null, null)]
    [InlineData(null, "auto")]
    [InlineData("false", null)]
    [InlineData("", "auto")]
    [InlineData("1", null)]
    public void Context_Create_AutoFormat_OutsideGitHubActions_IsStandard(string? value, string? option)
    {
        // Arrange: an environment without GitHub Actions, or with another value
        string[] args = option is null ? [] : ["-f", option];

        // Act: create the context with the injected environment
        using var context = Context.Create(args, name => name == "GITHUB_ACTIONS" ? value : null);

        // Assert: the standard format is chosen
        Assert.Equal(OutputFormat.Standard, context.Format);
    }

    /// <summary>
    ///     Test that a format that is named stays as named under GitHub Actions.
    /// </summary>
    /// <param name="name">The format name.</param>
    /// <param name="expected">The expected format.</param>
    [Theory]
    [InlineData("standard", "Standard")]
    [InlineData("parsable", "Parsable")]
    [InlineData("github", "GitHub")]
    [InlineData("json", "Json")]
    public void Context_Create_ExplicitFormat_UnderGitHubActions_IsUnchanged(string name, string expected)
    {
        // Act: create the context under GitHub Actions with the format named
        using var context = Context.Create(["--format", name], NotUnderGitHubActions);
        using var underActions = Context.Create(["--format", name], variable => variable == "GITHUB_ACTIONS" ? "true" : null);

        // Assert: the format is the one named in both environments
        Assert.Equal(expected, context.Format.ToString());
        Assert.Equal(expected, underActions.Format.ToString());
    }

    /// <summary>
    ///     Test that the strict flags set strict mode.
    /// </summary>
    /// <param name="option">The option spelling.</param>
    [Theory]
    [InlineData("-s")]
    [InlineData("--strict")]
    public void Context_Create_StrictFlag_SetsStrict(string option)
    {
        // Act: execute the operation being tested
        using var context = Context.Create([option]);

        // Assert: strict is set
        Assert.True(context.Strict);
    }

    /// <summary>
    ///     Test that the no-warnings flag is parsed.
    /// </summary>
    [Fact]
    public void Context_Create_NoWarningsFlag_SetsNoWarnings()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--no-warnings"]);

        // Assert: warnings are switched off
        Assert.True(context.NoWarnings);
    }

    /// <summary>
    ///     Test that the list-files flag is parsed.
    /// </summary>
    [Fact]
    public void Context_Create_ListFilesFlag_SetsListFiles()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--list-files"]);

        // Assert: listing is requested
        Assert.True(context.ListFiles);
    }

    /// <summary>
    ///     Test that the fix flag is parsed and does not imply a dry run.
    /// </summary>
    [Fact]
    public void Context_Create_FixFlag_SetsFixOnly()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--fix"]);

        // Assert: fixing is requested, writing is not switched off
        Assert.True(context.Fix);
        Assert.False(context.DryRun);
    }

    /// <summary>
    ///     Test that the dry-run flag is parsed together with the fix flag, whatever the order.
    /// </summary>
    /// <param name="first">The first argument.</param>
    /// <param name="second">The second argument.</param>
    [Theory]
    [InlineData("--fix", "--dry-run")]
    [InlineData("--dry-run", "--fix")]
    public void Context_Create_FixAndDryRunFlags_SetsBoth(string first, string second)
    {
        // Act: execute the operation being tested
        using var context = Context.Create([first, second]);

        // Assert: both are set
        Assert.True(context.Fix);
        Assert.True(context.DryRun);
    }

    /// <summary>
    ///     Test that the unsafe-fixes flag is parsed together with the fix flag, whatever the order, and is off by default.
    /// </summary>
    /// <param name="first">The first argument.</param>
    /// <param name="second">The second argument.</param>
    [Theory]
    [InlineData("--fix", "--unsafe-fixes")]
    [InlineData("--unsafe-fixes", "--fix")]
    public void Context_Create_FixAndUnsafeFixesFlags_SetsBoth(string first, string second)
    {
        // Act: execute the operation being tested
        using var context = Context.Create([first, second]);
        using var plain = Context.Create(["--fix"]);

        // Assert: both are set, and a plain fix does not enable the unsafe fixes
        Assert.True(context.Fix);
        Assert.True(context.UnsafeFixes);
        Assert.False(plain.UnsafeFixes);
    }

    /// <summary>
    ///     Test that the unsafe-fixes flag is also valid with a dry run.
    /// </summary>
    [Fact]
    public void Context_Create_FixDryRunAndUnsafeFixes_ParsesAllOfThem()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--fix", "--dry-run", "--unsafe-fixes"]);

        // Assert: all three are set
        Assert.True(context.Fix);
        Assert.True(context.DryRun);
        Assert.True(context.UnsafeFixes);
    }

    /// <summary>
    ///     Test that the unsafe-fixes flag without fix is a usage error.
    /// </summary>
    [Fact]
    public void Context_Create_UnsafeFixesWithoutFix_ThrowsArgumentException()
    {
        // Act & Assert: the message names both options
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--unsafe-fixes", "a.yaml"]));
        Assert.Contains("--unsafe-fixes can only be used together with --fix", exception.Message);
    }

    /// <summary>
    ///     Test that a dry run without fix is a usage error.
    /// </summary>
    [Fact]
    public void Context_Create_DryRunWithoutFix_ThrowsArgumentException()
    {
        // Act & Assert: the message names both options
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--dry-run", "a.yaml"]));
        Assert.Contains("--dry-run can only be used together with --fix", exception.Message);
    }

    /// <summary>
    ///     Test that fixing and listing files are exclusive, whatever the order.
    /// </summary>
    /// <param name="first">The first argument.</param>
    /// <param name="second">The second argument.</param>
    [Theory]
    [InlineData("--fix", "--list-files")]
    [InlineData("--list-files", "--fix")]
    public void Context_Create_FixWithListFiles_ThrowsArgumentException(string first, string second)
    {
        // Act & Assert: the message names both options
        var exception = Assert.Throws<ArgumentException>(() => Context.Create([first, second]));
        Assert.Contains("--fix and --list-files cannot be used together", exception.Message);
    }

    /// <summary>
    ///     Test that a dry run with listing is a usage error even when fix is given.
    /// </summary>
    [Fact]
    public void Context_Create_FixDryRunWithListFiles_ThrowsArgumentException()
    {
        // Act & Assert: listing never combines with fixing
        Assert.Throws<ArgumentException>(() => Context.Create(["--fix", "--dry-run", "--list-files"]));
    }

    /// <summary>
    ///     Test that the fix and dry-run flags combine with the format, severity, configuration, and path options.
    /// </summary>
    [Fact]
    public void Context_Create_FixAndDryRunWithOtherOptions_ParsesAllOfThem()
    {
        // Act: the flags are mixed with every option that a lint run takes
        using var context = Context.Create(
            ["--fix", "-f", "json", "--dry-run", "--strict", "--no-warnings", "--config", "c.yaml", "a.yaml", "dir"]);

        // Assert: every option is kept
        Assert.True(context.Fix);
        Assert.True(context.DryRun);
        Assert.Equal(OutputFormat.Json, context.Format);
        Assert.True(context.Strict);
        Assert.True(context.NoWarnings);
        Assert.Equal("c.yaml", context.ConfigFile);
        Assert.Equal(["a.yaml", "dir"], context.Paths);
    }

    /// <summary>
    ///     Test that the fix and dry-run flags combine with configuration data.
    /// </summary>
    [Fact]
    public void Context_Create_FixWithConfigData_ParsesBoth()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["-d", "relaxed", "--fix"]);

        // Assert: the data and the flag are kept
        Assert.Equal("relaxed", context.ConfigData);
        Assert.True(context.Fix);
    }

    /// <summary>
    ///     Test that an argument after the double dash is a path even when it is spelled like the fix option.
    /// </summary>
    [Fact]
    public void Context_Create_FixAfterDoubleDash_IsTreatedAsPath()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--", "--fix"]);

        // Assert: the argument is a path, so fixing is not requested
        Assert.False(context.Fix);
        Assert.Equal(["--fix"], context.Paths);
    }

    /// <summary>
    ///     Test that a requested exit code of 2 is the exit code when there are no errors.
    /// </summary>
    [Fact]
    public void Context_RequestExitCode_Two_ExitCodeIsTwo()
    {
        // Arrange: a context without errors
        using var context = Context.Create([]);

        // Act: execute the operation being tested
        context.RequestExitCode(2);

        // Assert: the requested code is the exit code
        Assert.Equal(2, context.ExitCode);
    }

    /// <summary>
    ///     Test that the boundary exit codes 0 and 1 are accepted.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Context_RequestExitCode_LowerBoundaryCodes_AreAccepted(int requested)
    {
        // Arrange: a context without errors
        using var context = Context.Create([]);

        // Act: request a documented exit code
        context.RequestExitCode(requested);

        // Assert: the requested code is the exit code
        Assert.Equal(requested, context.ExitCode);
    }

    /// <summary>
    ///     Test that an exit code outside 0, 1, and 2 is rejected and leaves the exit code unchanged.
    /// </summary>
    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    public void Context_RequestExitCode_OutOfRange_ThrowsAndKeepsExitCode(int requested)
    {
        // Arrange: a context without errors
        using var context = Context.Create([]);

        // Act: request an undocumented exit code
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => context.RequestExitCode(requested));

        // Assert: the parameter is named and the exit code is still success
        Assert.Equal("exitCode", exception.ParamName);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test that the highest requested exit code wins, and a lower request does not lower it.
    /// </summary>
    [Fact]
    public void Context_RequestExitCode_LowerAfterHigher_KeepsHighest()
    {
        // Arrange: a context without errors
        using var context = Context.Create([]);

        // Act: request a high code, then a lower one
        context.RequestExitCode(2);
        context.RequestExitCode(1);

        // Assert: the high code stays
        Assert.Equal(2, context.ExitCode);
    }

    /// <summary>
    ///     Test that an error and a request combine to the highest exit code.
    /// </summary>
    [Fact]
    public void Context_ExitCode_ErrorAndRequestedTwo_ReturnsTwo()
    {
        // Arrange: a context with an error written
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);
            using var context = Context.Create([]);
            context.WriteError("Test error message");

            // Act: execute the operation being tested
            context.RequestExitCode(2);

            // Assert: the larger of the two wins
            Assert.Equal(2, context.ExitCode);
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that a note goes to stderr and does not fail the run.
    /// </summary>
    [Fact]
    public void Context_WriteNote_NotSilent_WritesToErrorWithoutFailing()
    {
        // Arrange: capture the console
        var originalOut = Console.Out;
        var originalError = Console.Error;
        try
        {
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();
            Console.SetOut(outWriter);
            Console.SetError(errWriter);
            using var context = Context.Create([]);

            // Act: execute the operation being tested
            context.WriteNote("A note");

            // Assert: stderr has the note, stdout does not, and the exit code is still 0
            Assert.Contains("A note", errWriter.ToString());
            Assert.DoesNotContain("A note", outWriter.ToString());
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that a note is hidden by the silent flag but still logged.
    /// </summary>
    [Fact]
    public void Context_WriteNote_SilentWithLog_WritesOnlyToLogFile()
    {
        // Arrange: capture the console and use a log file
        var originalError = Console.Error;
        var logFile = Path.GetTempFileName();
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);
            using (var context = Context.Create(["--silent", "--log", logFile]))
            {
                // Act: execute the operation being tested
                context.WriteNote("A note");
            }

            // Assert: the console has nothing and the log has the note
            Assert.DoesNotContain("A note", errWriter.ToString());
            Assert.Contains("A note", File.ReadAllText(logFile));
        }
        finally
        {
            Console.SetError(originalError);
            File.Delete(logFile);
        }
    }

    /// <summary>
    ///     Test that an option in the place of the value of an option that takes a value is rejected.
    /// </summary>
    /// <param name="option">The option that takes a value.</param>
    /// <param name="next">The recognized option that follows it.</param>
    [Theory]
    [InlineData("--log", "--validate")]
    [InlineData("--results", "--validate")]
    [InlineData("--result", "--silent")]
    [InlineData("--depth", "--silent")]
    [InlineData("-c", "--strict")]
    [InlineData("--config", "-s")]
    [InlineData("-d", "--no-warnings")]
    [InlineData("--config-data", "--list-files")]
    [InlineData("-f", "--format")]
    [InlineData("--format", "-v")]
    [InlineData("--log", "--")]
    [InlineData("-c", "--fix")]
    [InlineData("--config", "--dry-run")]
    [InlineData("-d", "--fix")]
    [InlineData("--config-data", "--dry-run")]
    [InlineData("-f", "--fix")]
    [InlineData("--format", "--dry-run")]
    [InlineData("--log", "--fix")]
    [InlineData("--results", "--dry-run")]
    public void Context_Create_OptionWithValue_FollowedByOption_ThrowsArgumentException(string option, string next)
    {
        // Act & Assert: the following option is not accepted as the value, and the message names both
        var exception = Assert.Throws<ArgumentException>(() => Context.Create([option, next, "a.yaml"]));
        Assert.Contains($"{option} requires", exception.Message);
        Assert.Contains($"'{next}'", exception.Message);
    }

    /// <summary>
    ///     Test that a value that starts with a dash but is not an option is still accepted as the value.
    /// </summary>
    [Fact]
    public void Context_Create_ConfigDataFlag_ValueStartsWithDash_SetsConfigData()
    {
        // Arrange: YAML that starts with a document marker, which looks like an option but is not one
        const string data = "--- {extends: default}";

        // Act: parse the data as the value of the option
        using var context = Context.Create(["-d", data]);

        // Assert: the value is kept
        Assert.Equal(data, context.ConfigData);
    }

    /// <summary>
    ///     Test that a log that cannot be written is reported once, fails the run, and does not throw.
    /// </summary>
    [Fact]
    public void Context_WriteLine_LogWriteFails_ReportsOnceAndDoesNotThrow()
    {
        // Arrange: a context whose log stream fails on every write, and a captured console
        var originalOut = Console.Out;
        var originalError = Console.Error;
        try
        {
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();
            Console.SetOut(outWriter);
            Console.SetError(errWriter);
            using var context = Context.Create([]);
            var stream = new FailingStream();
            context.UseLogStream(stream);
            stream.FailWrites = true;

            // Act: write through every channel; none may throw
            context.WriteLine("first");
            context.WriteLine("second");
            context.WriteNote("note");

            // Assert: the console output is intact, the loss of the log is reported once, and the run fails
            Assert.Contains("first", outWriter.ToString());
            Assert.Contains("second", outWriter.ToString());
            var error = errWriter.ToString();
            Assert.Contains("log file failed", error);
            Assert.Equal(1, error.Split("log file failed").Length - 1);
            Assert.Equal(1, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that a log write failure in silent mode still fails the run without any console output.
    /// </summary>
    [Fact]
    public void Context_WriteError_SilentLogWriteFails_FailsRunWithoutThrowing()
    {
        // Arrange: a silent context whose log stream fails
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);
            using var context = Context.Create(["--silent"]);
            var stream = new FailingStream();
            context.UseLogStream(stream);
            stream.FailWrites = true;

            // Act: write an error, which goes to the failing log
            context.WriteError("An error");

            // Assert: nothing on the console, and the exit code is 1
            Assert.Equal(string.Empty, errWriter.ToString());
            Assert.Equal(1, context.ExitCode);
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that disposing a context whose log cannot be flushed or closed does not throw.
    /// </summary>
    [Fact]
    public void Context_Dispose_LogCloseFails_DoesNotThrow()
    {
        // Arrange: a context whose log stream fails when it is flushed or disposed, but not when written
        var context = Context.Create(["--silent"]);
        var stream = new FailingStream();
        context.UseLogStream(stream);
        context.WriteLine("kept");
        stream.FailClose = true;

        // Act & Assert: disposal swallows the failure, and it can be repeated
        var exception = Record.Exception(context.Dispose);
        Assert.Null(exception);
        Assert.Null(Record.Exception(context.Dispose));
    }
}


