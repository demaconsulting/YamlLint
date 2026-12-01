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

namespace DemaConsulting.YamlLint.Tool.Tests.Cli;

/// <summary>
///     Subsystem tests for the CLI subsystem covering Context and Program integration.
/// </summary>
[Collection("Sequential")]
public class CliSubsystemTests
{
    /// <summary>
    ///     Test that Context and Program work together to handle version flag workflow.
    /// </summary>
    [Fact]
    public void CliSubsystem_VersionFlow_ContextAndProgram_DisplaysVersionAndExits()
    {
        // Arrange: command line arguments with version flag; capture console output
        var args = new[] { "--version" };
        var originalOut = Console.Out;
        using var capturedOut = new StringWriter();

        try
        {
            Console.SetOut(capturedOut);

            // Act: create context and run program logic
            using var context = Context.Create(args);
            Program.Run(context);

            // Assert: version flag is parsed, version text is displayed, and exit code is success
            Assert.True(context.Version, "Context should parse version flag");
            Assert.Equal(0, context.ExitCode);
            Assert.Contains(Program.Version, capturedOut.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Context and Program work together to handle the -v short version flag.
    /// </summary>
    [Fact]
    public void CliSubsystem_VersionFlow_ContextAndProgram_DisplaysVersionAndExits_WithShortVFlag()
    {
        // Arrange: command line arguments with -v short version flag; capture console output
        var args = new[] { "-v" };
        var originalOut = Console.Out;
        using var capturedOut = new StringWriter();

        try
        {
            Console.SetOut(capturedOut);

            // Act: create context and run program logic
            using var context = Context.Create(args);
            Program.Run(context);

            // Assert: version flag is parsed, version text is displayed, and exit code is success
            Assert.True(context.Version, "Context should parse -v flag as version");
            Assert.Equal(0, context.ExitCode);
            Assert.Contains(Program.Version, capturedOut.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Context and Program work together to handle help flag workflow.
    /// </summary>
    [Fact]
    public void CliSubsystem_HelpFlow_ContextAndProgram_DisplaysHelpAndExits()
    {
        // Arrange: command line arguments with help flag; capture console output
        var args = new[] { "--help" };
        var originalOut = Console.Out;
        using var capturedOut = new StringWriter();

        try
        {
            Console.SetOut(capturedOut);

            // Act: create context and run program logic
            using var context = Context.Create(args);
            Program.Run(context);

            // Assert: help flag is parsed, usage text is displayed, and exit code is success
            Assert.True(context.Help, "Context should parse help flag");
            Assert.Equal(0, context.ExitCode);
            var output = capturedOut.ToString();
            Assert.Contains("Usage:", output);
            Assert.Contains("Options:", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Context and Program work together to handle the -? short help flag.
    /// </summary>
    [Fact]
    public void CliSubsystem_HelpFlow_ContextAndProgram_DisplaysHelpAndExits_WithShortQuestionFlag()
    {
        // Arrange: command line arguments with -? short help flag; capture console output
        var args = new[] { "-?" };
        var originalOut = Console.Out;
        using var capturedOut = new StringWriter();

        try
        {
            Console.SetOut(capturedOut);

            // Act: create context and run program logic
            using var context = Context.Create(args);
            Program.Run(context);

            // Assert: help flag is parsed, usage text is displayed, and exit code is success
            Assert.True(context.Help, "Context should parse -? flag as help");
            Assert.Equal(0, context.ExitCode);
            var output = capturedOut.ToString();
            Assert.Contains("Usage:", output);
            Assert.Contains("Options:", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Context and Program work together to handle the -h short help flag.
    /// </summary>
    [Fact]
    public void CliSubsystem_HelpFlow_ContextAndProgram_DisplaysHelpAndExits_WithShortHFlag()
    {
        // Arrange: command line arguments with -h short help flag; capture console output
        var args = new[] { "-h" };
        var originalOut = Console.Out;
        using var capturedOut = new StringWriter();

        try
        {
            Console.SetOut(capturedOut);

            // Act: create context and run program logic
            using var context = Context.Create(args);
            Program.Run(context);

            // Assert: help flag is parsed, usage text is displayed, and exit code is success
            Assert.True(context.Help, "Context should parse -h flag as help");
            Assert.Equal(0, context.ExitCode);
            var output = capturedOut.ToString();
            Assert.Contains("Usage:", output);
            Assert.Contains("Options:", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Context and Program work together to handle validation flag workflow.
    /// </summary>
    [Fact]
    public void CliSubsystem_ValidateFlow_ContextAndProgram_RunsValidationAndExits()
    {
        // Arrange: command line arguments with validate flag; capture console output
        var args = new[] { "--validate" };
        var originalOut = Console.Out;
        using var capturedOut = new StringWriter();

        try
        {
            Console.SetOut(capturedOut);

            // Act: create context and run program logic
            using var context = Context.Create(args);
            Program.Run(context);

            // Assert: validate flag is parsed, summary is output, and exit code is success
            Assert.True(context.Validate, "Context should parse validate flag");
            Assert.Equal(0, context.ExitCode);
            Assert.Contains("Total Tests:", capturedOut.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Context and Program work together to handle silent flag workflow.
    /// </summary>
    [Fact]
    public void CliSubsystem_SilentFlow_ContextAndProgram_SuppressesOutput()
    {
        // Arrange: command line arguments with version and silent flags; capture console streams
        var args = new[] { "--version", "--silent" };
        var originalOut = Console.Out;
        var originalError = Console.Error;
        using var capturedOut = new StringWriter();
        using var capturedError = new StringWriter();

        try
        {
            Console.SetOut(capturedOut);
            Console.SetError(capturedError);

            // Act: create context and run program logic
            using var context = Context.Create(args);
            Program.Run(context);

            // Assert: silent flag is parsed, exit code is success, and no console output is produced
            Assert.True(context.Silent, "Context should parse silent flag");
            Assert.Equal(0, context.ExitCode);
            Assert.Equal(string.Empty, capturedOut.ToString());
            Assert.Equal(string.Empty, capturedError.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Context and Program work together to handle results flag workflow.
    /// </summary>
    [Fact]
    public void CliSubsystem_ResultsFlow_ContextAndProgram_WritesResultsFile()
    {
        // Arrange: temporary results file path and validation command with results output
        var tempDir = Path.GetTempPath();
        var resultsFile = Path.Combine(tempDir, $"cli_test_{Guid.NewGuid()}.trx");
        var args = new[] { "--validate", "--silent", "--results", resultsFile };

        try
        {
            // Act: create context and run program logic
            using var context = Context.Create(args);
            Program.Run(context);

            // Assert: results flag is parsed, validation runs, and results file is written
            Assert.Equal(resultsFile, context.ResultsFile);
            Assert.Equal(0, context.ExitCode);
            Assert.True(File.Exists(resultsFile), "Results file should be written to specified path");
        }
        finally
        {
            // Cleanup
            if (File.Exists(resultsFile))
            {
                File.Delete(resultsFile);
            }
        }
    }

    /// <summary>
    ///     Test that Context and Program work together to handle log flag workflow.
    /// </summary>
    [Fact]
    public void CliSubsystem_LogFlow_ContextAndProgram_WritesLogFile()
    {
        // Arrange: temporary log file path and version command with log output
        var tempDir = Path.GetTempPath();
        var logFile = Path.Combine(tempDir, $"cli_test_{Guid.NewGuid()}.log");
        var args = new[] { "--version", "--log", logFile };

        try
        {
            // Act: create context and run program logic
            using (var context = Context.Create(args))
            {
                Program.Run(context);

                // Assert: version flag is parsed and exit code is success
                Assert.True(context.Version, "Context should parse version flag");
                Assert.Equal(0, context.ExitCode);
            }

            // Assert: log file is written with version output
            Assert.True(File.Exists(logFile), "Log file should be created at specified path");
            var logContent = File.ReadAllText(logFile);
            Assert.False(string.IsNullOrWhiteSpace(logContent), "Log file should contain version output");
        }
        finally
        {
            // Cleanup
            if (File.Exists(logFile))
            {
                File.Delete(logFile);
            }
        }
    }

    /// <summary>
    ///     Test that Program rejects unknown arguments, writes an error to stderr, and exits non-zero.
    /// </summary>
    [Fact]
    public void CliSubsystem_InvalidArgs_ContextAndProgram_RejectsUnknownArgumentsAndExitsNonZero()
    {
        // Arrange: unknown command-line argument
        var args = new[] { "--unknown-flag" };

        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);

            // Act: invoke the actual CLI entry point with an unknown flag
            var result = Program.Main(args);

            // Assert: invalid arguments produce a non-zero exit code and an error on stderr
            Assert.Equal(1, result);
            var errorOutput = errWriter.ToString();
            Assert.False(string.IsNullOrWhiteSpace(errorOutput), "Program should write an error to stderr for unknown arguments");
            Assert.Contains("--unknown-flag", errorOutput);
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Context writes error messages to stderr.
    /// </summary>
    [Fact]
    public void CliSubsystem_ErrorOutput_ContextAndProgram_WritesErrorToStderr()
    {
        // Arrange: redirect stderr to capture error output
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);
            using var context = Context.Create([]);

            // Act: write an error message through the context
            context.WriteError("Test error message");

            // Assert: error is written to stderr and exit code reflects failure
            var errorOutput = errWriter.ToString();
            Assert.Contains("Test error message", errorOutput);
            Assert.Equal(1, context.ExitCode);
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Context and Program work together to handle the --result legacy alias for results.
    /// </summary>
    [Fact]
    public void CliSubsystem_ResultAliasFlow_ContextAndProgram_WritesResultsFile()
    {
        // Arrange: temporary results file path and validation command with legacy --result alias
        var tempDir = Path.GetTempPath();
        var resultsFile = Path.Combine(tempDir, $"cli_test_{Guid.NewGuid()}.trx");
        var args = new[] { "--validate", "--silent", "--result", resultsFile };

        try
        {
            // Act: create context and run program logic
            using var context = Context.Create(args);
            Program.Run(context);

            // Assert: legacy --result alias is parsed, validation runs, and results file is written
            Assert.Equal(resultsFile, context.ResultsFile);
            Assert.Equal(0, context.ExitCode);
            Assert.True(File.Exists(resultsFile), "Results file should be written to specified path");
        }
        finally
        {
            // Cleanup
            if (File.Exists(resultsFile))
            {
                File.Delete(resultsFile);
            }
        }
    }

    /// <summary>
    ///     Test that Context and Program work together to handle depth flag with self-validation.
    /// </summary>
    [Fact]
    public void CliSubsystem_DepthFlow_ContextAndProgram_AdjustsHeadingDepth()
    {
        // Arrange: command line with --validate, --depth 2, and a log file to capture output
        var tempDir = Path.GetTempPath();
        var logFile = Path.Combine(tempDir, $"cli_test_{Guid.NewGuid()}.log");
        var args = new[] { "--validate", "--silent", "--depth", "2", "--log", logFile };

        try
        {
            // Act: create context and run program logic
            using (var context = Context.Create(args))
            {
                Program.Run(context);

                // Assert: depth is parsed correctly
                Assert.Equal(2, context.HeadingDepth);
                Assert.Equal(0, context.ExitCode);
            }

            // Assert: log contains level-2 heading
            var logContent = File.ReadAllText(logFile);
            Assert.Contains("## DEMA Consulting", logContent);
        }
        finally
        {
            // Cleanup
            if (File.Exists(logFile))
            {
                File.Delete(logFile);
            }
        }
    }

    /// <summary>
    ///     Test that the help command prints a requested topic from the built-in help cards.
    /// </summary>
    [Fact]
    public void CliSubsystem_HelpCommand_TopicRequested_PrintsTopic()
    {
        // Arrange: a help command that writes to memory
        using var output = new StringWriter();
        using var error = new StringWriter();
        var command = HelpCommand.Create(output, error);

        // Act: ask for the command-line topic
        var answered = command.TryRun(["help", "command-line"], out var exitCode);

        // Assert: the topic card is printed and the exit code is success
        Assert.True(answered);
        Assert.Equal(0, exitCode);
        Assert.Contains("# Command-line options", output.ToString());
    }

    /// <summary>
    ///     Test that Context, Program, and LintCommand lint exactly the given paths.
    /// </summary>
    [Fact]
    public void CliSubsystem_LintFlow_PathsGiven_ReportsProblemsOfThosePathsOnly()
    {
        // Arrange: two bad files, of which only one is given
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        sandbox.Write("one/a.yaml", LintSandbox.TrailingSpacesYaml);
        sandbox.Write("two/b.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: lint one directory
        var exitCode = LintSandbox.Run("one");

        // Assert: only the given path is reported
        Assert.Equal(1, exitCode);
        Assert.Contains("one/a.yaml", sandbox.Output);
        Assert.DoesNotContain("two/b.yaml", sandbox.Output);
    }

    /// <summary>
    ///     Test that the inline configuration option takes precedence over the discovered file.
    /// </summary>
    [Fact]
    public void CliSubsystem_ConfigFlow_ConfigDataOption_OverridesDiscoveredFile()
    {
        // Arrange: a discovered configuration that reports the problem
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: lint with and without the inline configuration
        var discovered = LintSandbox.Run("a.yaml");
        var inline = LintSandbox.Run("-d", "{extends: default, rules: {trailing-spaces: disable}}", "a.yaml");

        // Assert: the discovered file reports, the inline data does not
        Assert.Equal(1, discovered);
        Assert.Equal(0, inline);
    }

    /// <summary>
    ///     Test that an invalid configuration is reported on stderr with its position.
    /// </summary>
    [Fact]
    public void CliSubsystem_ConfigFlow_InvalidConfiguration_ReportsPositionedErrorAndExitsOne()
    {
        // Arrange: a configuration with an unknown rule
        using var sandbox = new LintSandbox();
        sandbox.Write("bad.yamllint", "extends: default\nrules:\n  no-such-rule: enable\n");
        sandbox.Write("a.yaml", LintSandbox.CleanYaml);

        // Act: lint with that configuration
        var exitCode = LintSandbox.Run("-c", "bad.yamllint", "a.yaml");

        // Assert: the error has file, line, and column
        Assert.Equal(1, exitCode);
        Assert.Contains("bad.yamllint(3,3): error: unknown rule", sandbox.Error);
    }

    /// <summary>
    ///     Test that every format reports the same problem.
    /// </summary>
    /// <param name="format">The format name.</param>
    /// <param name="expected">A fragment that the format shows for the problem.</param>
    [Theory]
    [InlineData("standard", "1:11  error    trailing spaces  (trailing-spaces)")]
    [InlineData("parsable", "a.yaml:1:11: [error] trailing spaces (trailing-spaces)")]
    [InlineData("github", "::error file=a.yaml,line=1,col=11,title=trailing-spaces::")]
    [InlineData("json", "\"rule\": \"trailing-spaces\"")]
    public void CliSubsystem_FormatFlow_EachFormat_ReportsSameProblem(string format, string expected)
    {
        // Arrange: a file with trailing spaces
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: lint with the format
        var exitCode = LintSandbox.Run("-f", format, "a.yaml");

        // Assert: the format shows the problem in its own way
        Assert.Equal(1, exitCode);
        Assert.Contains(expected, sandbox.Output);
    }

    /// <summary>
    ///     Test that strict mode turns warnings alone into exit code 2, and no-warnings hides them.
    /// </summary>
    [Fact]
    public void CliSubsystem_ExitCodeFlow_StrictWarnings_ExitsTwoUnlessHidden()
    {
        // Arrange: a configuration that makes long lines warnings, and a long line
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\nrules:\n  line-length:\n    level: warning\n");
        sandbox.Write("a.yaml", LintSandbox.LongLineYaml);

        // Act: lint without strict, with strict, and with strict and no-warnings
        var lenient = LintSandbox.Run("a.yaml");
        var strict = LintSandbox.Run("-s", "a.yaml");
        var hidden = LintSandbox.Run("-s", "--no-warnings", "a.yaml");

        // Assert: 0, 2, and 0
        Assert.Equal(0, lenient);
        Assert.Equal(2, strict);
        Assert.Equal(0, hidden);
    }

    /// <summary>
    ///     Test that the list option lists the files that would be linted.
    /// </summary>
    [Fact]
    public void CliSubsystem_ListFilesFlow_ListsSelectedFilesWithoutLinting()
    {
        // Arrange: a bad file
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: list the files
        var exitCode = LintSandbox.Run("--list-files");

        // Assert: the file is listed and its problem is not reported
        Assert.Equal(0, exitCode);
        Assert.Equal(".yamllint.yaml\na.yaml\n", sandbox.Output.ReplaceLineEndings("\n"));
    }

    /// <summary>
    ///     Test that the standard report points at the help of each reported rule.
    /// </summary>
    [Fact]
    public void CliSubsystem_HintFlow_StandardReport_PointsToRuleHelp()
    {
        // Arrange: a file with a long line
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        sandbox.Write("a.yaml", LintSandbox.LongLineYaml);

        // Act: lint the file
        var exitCode = LintSandbox.Run("a.yaml");

        // Assert: the report names the help command of the rule
        Assert.Equal(1, exitCode);
        Assert.Contains("Rule help: yamllint help line-length", sandbox.Output);
    }

    /// <summary>
    ///     Test that a missing path is a failure on stderr while the other paths are still linted.
    /// </summary>
    [Fact]
    public void CliSubsystem_FailureFlow_MissingPath_ReportsFailureAndLintsOtherPaths()
    {
        // Arrange: a bad file and a path that does not exist
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: lint both paths
        var exitCode = LintSandbox.Run("missing.yaml", "a.yaml");

        // Assert: the failure is on stderr, the problem on stdout, and the exit code is 1
        Assert.Equal(1, exitCode);
        Assert.Contains("missing.yaml", sandbox.Error);
        Assert.Contains("(trailing-spaces)", sandbox.Output);
    }
}
