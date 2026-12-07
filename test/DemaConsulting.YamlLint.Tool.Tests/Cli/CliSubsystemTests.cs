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

using System.Text.Json;
using DemaConsulting.HelpCards.Catalog;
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
    ///     Test that the help command without a topic prints the index with the id and description of every root topic.
    /// </summary>
    [Fact]
    public void CliSubsystem_HelpCommand_NoTopic_PrintsIndexOfAllRootTopics()
    {
        // Arrange: a help command that writes to memory
        using var output = new StringWriter();
        using var error = new StringWriter();
        var command = HelpCommand.Create(output, error);

        // Act: ask for the help without a topic
        var answered = command.TryRun(["help"], out var exitCode);

        // Assert: the index lists every root topic, including fixing, and nothing is an error
        Assert.True(answered);
        Assert.Equal(0, exitCode);
        Assert.Equal(string.Empty, error.ToString());
        Assert.Contains($"Help topics ({HelpCommand.ToolName} help <topic>):", output.ToString());
        foreach (var topic in HelpCommand.RootCardIds)
        {
            Assert.Matches($@"(?m)^[ \t]*{topic}[ \t]{{2,}}\S", output.ToString());
        }

        Assert.Matches(@"(?m)^[ \t]*fixing[ \t]{2,}\S", output.ToString());
    }

    /// <summary>
    ///     Test that the help command answers an unknown topic with exit code 2 and a suggestion.
    /// </summary>
    [Fact]
    public void CliSubsystem_HelpCommand_UnknownTopic_ExitsTwoWithSuggestion()
    {
        // Arrange: a help command that writes to memory
        using var output = new StringWriter();
        using var error = new StringWriter();
        var command = HelpCommand.Create(output, error);

        // Act: ask for a topic that is one letter off the fixing topic
        var answered = command.TryRun(["help", "fixing" + "x"], out var exitCode);

        // Assert: the command answered, failed with exit code 2, and suggested the fixing topic
        Assert.True(answered);
        Assert.Equal(2, exitCode);
        Assert.Contains("Did you mean", $"{output}{error}");
        Assert.Contains("fixing", $"{output}{error}");
    }

    /// <summary>
    ///     Test that the help command prints the topic that a likely name, an alias, stands for.
    /// </summary>
    [Fact]
    public void CliSubsystem_HelpCommand_TopicAlias_PrintsTheAliasedTopic()
    {
        // Arrange: a help command that writes to memory, and the topic the alias stands for
        using var output = new StringWriter();
        using var error = new StringWriter();
        var command = HelpCommand.Create(output, error);
        var catalog = HelpCatalog.Create(HelpCommand.CreateOptions().GetCatalogConfiguration());
        var expected = catalog.Find("output-formats");
        Assert.NotNull(expected);

        // Act: ask for the topic by its alias
        var answered = command.TryRun(["help", "format"], out var exitCode);

        // Assert: the card of the aliased topic was printed
        Assert.True(answered);
        Assert.Equal(0, exitCode);
        Assert.StartsWith($"# {expected.Title}", output.ToString());
    }

    /// <summary>
    ///     Test that the help command prints the fixing topic, one of its child topics, and one of its examples.
    /// </summary>
    [Fact]
    public void CliSubsystem_HelpCommand_FixingTopic_PrintsTopicChildAndExample()
    {
        // Arrange: the shipped catalog, whose fixing topic has child topics and examples
        var catalog = HelpCatalog.Create(HelpCommand.CreateOptions().GetCatalogConfiguration());
        var fixing = catalog.Find("fixing");
        Assert.NotNull(fixing);
        var example = fixing.Examples[0].Name;

        // Act: print the topic, a child topic, and an example, each with its own help command
        string[][] requests = [["help", "fixing"], ["help", "fixing/rules"], ["help", "fixing", "--example", example]];
        var results = new List<(bool Answered, int ExitCode, string Output)>();
        foreach (var request in requests)
        {
            using var output = new StringWriter();
            using var error = new StringWriter();
            var answered = HelpCommand.Create(output, error).TryRun(request, out var exitCode);
            results.Add((answered, exitCode, output.ToString()));
        }

        // Assert: every request was answered with success and printed something; the topic has its title
        Assert.All(results, result =>
        {
            Assert.True(result.Answered);
            Assert.Equal(0, result.ExitCode);
            Assert.NotEqual(string.Empty, result.Output.Trim());
        });
        Assert.StartsWith($"# {fixing.Title}", results[0].Output);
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
    ///     Test that the text formats report the same problem, each with its exact contract.
    /// </summary>
    /// <param name="format">The format name.</param>
    /// <param name="expected">The complete output that the format gives for the problem.</param>
    [Theory]
    [InlineData(
        "standard",
        "a.yaml\n  2:11  error    trailing spaces  (trailing-spaces)\n\n" +
        "1 problem: 1 error, 0 warnings in 1 file\n" +
        "Rule help: yamllint help trailing-spaces\nAll help topics: yamllint help\n")]
    [InlineData("parsable", "a.yaml:2:11: [error] trailing spaces (trailing-spaces)\n")]
    [InlineData("github", "::error file=a.yaml,line=2,col=11,title=trailing-spaces::trailing spaces (trailing-spaces)\n")]
    public void CliSubsystem_FormatFlow_TextFormat_ReportsProblemWithExactContract(string format, string expected)
    {
        // Arrange: a file with trailing spaces
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: lint with the format
        var exitCode = LintSandbox.Run("-f", format, "a.yaml");

        // Assert: the whole output is the contract of the format
        Assert.Equal(1, exitCode);
        Assert.Equal(expected, sandbox.Output.ReplaceLineEndings("\n"));
    }

    /// <summary>
    ///     Test that the JSON format is one valid object with every documented member and value.
    /// </summary>
    [Fact]
    public void CliSubsystem_FormatFlow_JsonFormat_ReportsCompleteObject()
    {
        // Arrange: a file with trailing spaces
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: lint with the JSON format
        var exitCode = LintSandbox.Run("-f", "json", "a.yaml");

        // Assert: the output parses as one object whose members have the documented values
        Assert.Equal(1, exitCode);
        using var document = JsonDocument.Parse(sandbox.Output);
        var root = document.RootElement;
        Assert.Equal("yamllint", root.GetProperty("tool").GetString());
        Assert.Equal(Program.Version, root.GetProperty("version").GetString());

        var summary = root.GetProperty("summary");
        Assert.Equal(1, summary.GetProperty("filesChecked").GetInt32());
        Assert.Equal(1, summary.GetProperty("errors").GetInt32());
        Assert.Equal(0, summary.GetProperty("warnings").GetInt32());
        Assert.Equal(0, summary.GetProperty("failures").GetInt32());
        Assert.Equal(1, summary.GetProperty("exitCode").GetInt32());
        Assert.False(summary.GetProperty("strict").GetBoolean());

        var problem = Assert.Single(root.GetProperty("problems").EnumerateArray());
        Assert.Equal("a.yaml", problem.GetProperty("file").GetString());
        Assert.Equal(2, problem.GetProperty("line").GetInt32());
        Assert.Equal(11, problem.GetProperty("column").GetInt32());
        Assert.Equal("error", problem.GetProperty("level").GetString());
        Assert.Equal("trailing-spaces", problem.GetProperty("rule").GetString());
        Assert.Equal("trailing spaces", problem.GetProperty("message").GetString());
        Assert.Equal("yamllint help trailing-spaces", problem.GetProperty("helpCommand").GetString());

        Assert.Equal(0, root.GetProperty("failures").GetArrayLength());
        Assert.Equal("yamllint help", root.GetProperty("help").GetProperty("index").GetString());
        Assert.Equal("yamllint help rules", root.GetProperty("help").GetProperty("rules").GetString());
    }

    /// <summary>
    ///     Test that special characters in a file name are escaped by the GitHub format and survive the JSON format.
    /// </summary>
    [Fact]
    public void CliSubsystem_FormatFlow_SpecialCharactersInFileName_AreEscapedOrRoundTripped()
    {
        // Arrange: a file whose name has the characters that a workflow command must escape (a colon is
        // not allowed in Windows file names, so percent and comma stand for them)
        const string name = "a,b%c.yaml";
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        sandbox.Write(name, LintSandbox.TrailingSpacesYaml);

        // Act: lint with the GitHub format and with the JSON format
        var githubExitCode = LintSandbox.Run("-f", "github", name);
        var githubRaw = sandbox.Output;
        var jsonExitCode = LintSandbox.Run("-f", "json", name);
        using var document = JsonDocument.Parse(sandbox.Output[githubRaw.Length..]);

        // Assert: the command escapes the file property, and the JSON value is the original name
        Assert.Equal(1, githubExitCode);
        Assert.Equal(
            "::error file=a%2Cb%25c.yaml,line=2,col=11,title=trailing-spaces::trailing spaces (trailing-spaces)\n",
            githubRaw.ReplaceLineEndings("\n"));
        Assert.Equal(1, jsonExitCode);
        Assert.Equal(name, document.RootElement.GetProperty("problems")[0].GetProperty("file").GetString());
    }

    /// <summary>
    ///     Test that strict mode turns warnings alone into exit code 2, and no-warnings hides them from the report
    ///     and the exit code.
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
        var lenientOutput = sandbox.Output;
        var strict = LintSandbox.Run("-s", "a.yaml");
        var strictOutput = sandbox.Output[lenientOutput.Length..];
        var hidden = LintSandbox.Run("-s", "--no-warnings", "a.yaml");
        var hiddenOutput = sandbox.Output[(lenientOutput.Length + strictOutput.Length)..];

        // Assert: 0, 2, and 0; the warning is reported unless hidden, and then absent from the report
        Assert.Equal(0, lenient);
        Assert.Contains("(line-length)", lenientOutput);
        Assert.Equal(2, strict);
        Assert.Contains("(line-length)", strictOutput);
        Assert.Equal(0, hidden);
        Assert.Equal(string.Empty, hiddenOutput);
    }

    /// <summary>
    ///     Test that a clean run exits with code 0 and reports nothing.
    /// </summary>
    [Fact]
    public void CliSubsystem_ExitCodeFlow_CleanRun_ExitsZero()
    {
        // Arrange: a clean file
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        sandbox.Write("a.yaml", LintSandbox.CleanYaml);

        // Act: lint the file, also with strict mode
        var exitCode = LintSandbox.Run("-s", "a.yaml");

        // Assert: success without output
        Assert.Equal(0, exitCode);
        Assert.Equal(string.Empty, sandbox.Output);
        Assert.Equal(string.Empty, sandbox.Error);
    }

    /// <summary>
    ///     Test that an error-level problem exits with code 1, also in strict mode.
    /// </summary>
    [Fact]
    public void CliSubsystem_ExitCodeFlow_ErrorProblem_ExitsOne()
    {
        // Arrange: a file with an error-level problem
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: lint the file without and with strict mode
        var lenient = LintSandbox.Run("a.yaml");
        var strict = LintSandbox.Run("--strict", "a.yaml");

        // Assert: exit code 1 both times, never 2
        Assert.Equal(1, lenient);
        Assert.Equal(1, strict);
    }

    /// <summary>
    ///     Test that a failure to check a path exits with code 1 although no problem was found.
    /// </summary>
    [Fact]
    public void CliSubsystem_ExitCodeFlow_FileFailure_ExitsOne()
    {
        // Arrange: no file with a problem, and a path that does not exist
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");

        // Act: lint the missing path
        var exitCode = LintSandbox.Run("missing.yaml");

        // Assert: the failure fails the run
        Assert.Equal(1, exitCode);
        Assert.Contains("missing.yaml", sandbox.Error);
    }

    /// <summary>
    ///     Test that a single file given as a path is linted, and nothing else.
    /// </summary>
    [Fact]
    public void CliSubsystem_LintFlow_FileGiven_ReportsProblemsOfThatFileOnly()
    {
        // Arrange: two bad files, of which only one is given
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);
        sandbox.Write("b.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: lint one file
        var exitCode = LintSandbox.Run("a.yaml");

        // Assert: only the given file is reported
        Assert.Equal(1, exitCode);
        Assert.Contains("a.yaml", sandbox.Output);
        Assert.DoesNotContain("b.yaml", sandbox.Output);
    }

    /// <summary>
    ///     Test that without a path the current directory is linted, recursively.
    /// </summary>
    [Fact]
    public void CliSubsystem_LintFlow_NoPaths_ReportsProblemsOfCurrentDirectory()
    {
        // Arrange: bad files in the current directory and a subdirectory
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);
        sandbox.Write("sub/b.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: lint without a path
        var exitCode = LintSandbox.Run();

        // Assert: both files are reported
        Assert.Equal(1, exitCode);
        Assert.Contains("a.yaml", sandbox.Output);
        Assert.Contains("sub/b.yaml", sandbox.Output);
    }

    /// <summary>
    ///     Test that the configuration file option takes precedence over the discovered configuration.
    /// </summary>
    [Fact]
    public void CliSubsystem_ConfigFlow_ConfigFileOption_OverridesDiscoveredFile()
    {
        // Arrange: a discovered configuration that reports the problem, and an explicit one that does not
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        sandbox.Write("off.yamllint", "extends: default\nrules:\n  trailing-spaces: disable\n");
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: lint with and without the explicit file
        var discovered = LintSandbox.Run("a.yaml");
        var explicitFile = LintSandbox.Run("-c", "off.yamllint", "a.yaml");

        // Assert: the discovered file reports, the explicit file does not
        Assert.Equal(1, discovered);
        Assert.Equal(0, explicitFile);
    }

    /// <summary>
    ///     Test that the default settings apply when no configuration is given or found.
    /// </summary>
    [Fact]
    public void CliSubsystem_ConfigFlow_NoConfiguration_UsesDefaultSettings()
    {
        // Arrange: a file with a problem and no configuration
        using var sandbox = new LintSandbox();
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: lint the file
        var exitCode = LintSandbox.Run("a.yaml");

        // Assert: the default settings report the problem
        Assert.Equal(1, exitCode);
        Assert.Contains("(trailing-spaces)", sandbox.Output);
    }

    /// <summary>
    ///     Test that the configuration file and configuration data options are rejected together, in either order.
    /// </summary>
    [Fact]
    public void CliSubsystem_ConfigFlow_ConfigFileAndConfigData_AreRejectedTogether()
    {
        // Arrange: a file and two conflicting ways to give the configuration
        using var sandbox = new LintSandbox();
        sandbox.Write("a.yaml", LintSandbox.CleanYaml);
        sandbox.Write("c.yamllint", "extends: default\n");

        // Act: run the tool with both options, in both orders
        var first = Program.Main(["-c", "c.yamllint", "-d", "relaxed", "a.yaml"]);
        var second = Program.Main(["-d", "relaxed", "--config", "c.yamllint", "a.yaml"]);

        // Assert: both runs are usage errors that lint nothing
        Assert.Equal(1, first);
        Assert.Equal(1, second);
        Assert.Contains("cannot be used together", sandbox.Error);
        Assert.Equal(string.Empty, sandbox.Output);
    }

    /// <summary>
    ///     Test that a directory without YAML files gives a note, not a failure.
    /// </summary>
    [Fact]
    public void CliSubsystem_NoFilesFlow_EmptyDirectory_WritesNoteAndExitsZero()
    {
        // Arrange: a directory without YAML files
        using var sandbox = new LintSandbox();
        sandbox.Write("notes.txt", "text\n");

        // Act: lint the current directory
        var exitCode = LintSandbox.Run();

        // Assert: the run did not fail, and the note says that nothing was checked
        Assert.Equal(0, exitCode);
        Assert.Equal(string.Empty, sandbox.Output);
        Assert.Contains("No YAML files were found", sandbox.Error);
    }

    /// <summary>
    ///     Test that a canceled run is a failure with exit code 1.
    /// </summary>
    [Fact]
    public void CliSubsystem_CancellationFlow_CanceledToken_ReportsFailureAndExitsOne()
    {
        // Arrange: a file to lint and a token that is already canceled
        using var sandbox = new LintSandbox();
        sandbox.Write("a.yaml", LintSandbox.CleanYaml);
        using var context = Context.Create(["a.yaml"]);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        // Act: run the program with the canceled token
        Program.RunWithCancellation(context, cancellation.Token);

        // Assert: the cancellation is reported on stderr and fails the run
        Assert.Equal(1, context.ExitCode);
        Assert.Contains("canceled", sandbox.Error);
    }

    /// <summary>
    ///     Test that an option in the place of an option value is a usage error with exit code 1.
    /// </summary>
    [Fact]
    public void CliSubsystem_InvalidArgs_OptionInPlaceOfValue_ExitsOne()
    {
        // Arrange: capture the console
        using var sandbox = new LintSandbox();

        // Act: run the tool with --validate where the results file belongs
        var exitCode = Program.Main(["--results", "--validate", "--silent"]);

        // Assert: the command line is rejected, and validation did not run
        Assert.Equal(1, exitCode);
        Assert.Contains("--results requires", sandbox.Error);
        Assert.DoesNotContain("Total Tests", sandbox.Output);
    }

    /// <summary>
    ///     Test that a log that cannot be written fails the run without an unhandled exception.
    /// </summary>
    [Fact]
    public void CliSubsystem_LogFlow_LogWriteFails_FailsRunWithoutException()
    {
        // Arrange: a context whose log fails, run on a version request
        using var sandbox = new LintSandbox();
        using var context = Context.Create(["--version"]);
        var stream = new FailingStream();
        context.UseLogStream(stream);
        stream.FailWrites = true;

        // Act: run the program logic
        var exception = Record.Exception(() => Program.Run(context));

        // Assert: no exception escapes, the version is still shown, and the run failed
        Assert.Null(exception);
        Assert.Contains(Program.Version, sandbox.Output);
        Assert.Equal(1, context.ExitCode);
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

    /// <summary>
    ///     Test that the fix option repairs a file that the lint run reports, and that the file then lints clean.
    /// </summary>
    [Fact]
    public void CliSubsystem_FixFlow_FileWithProblem_FixesFileAndLintsCleanAfterwards()
    {
        // Arrange: a file with a problem that a fix repairs
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        var path = sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);
        var before = LintSandbox.Run("a.yaml");
        var lintOutput = sandbox.Output;

        // Act: fix the file, then lint it again
        var fixExitCode = LintSandbox.Run("--fix", "a.yaml");
        var fixOutput = sandbox.Output[lintOutput.Length..];
        var after = LintSandbox.Run("a.yaml");

        // Assert: the problem was reported, the fix succeeded and rewrote the file, and the lint is now clean
        Assert.Equal(1, before);
        Assert.Contains("(trailing-spaces)", lintOutput);
        Assert.Equal(0, fixExitCode);
        Assert.Contains("a.yaml: fixed 1 problem (trailing-spaces 1)", fixOutput);
        Assert.Contains("Fixed 1 problem in 1 file.", fixOutput);
        Assert.Equal(LintSandbox.CleanYaml, File.ReadAllText(path));
        Assert.Equal(0, after);
        Assert.Equal(lintOutput.Length + fixOutput.Length, sandbox.Output.Length);
    }

    /// <summary>
    ///     Test that a dry run shows the change, writes nothing, and fails the run.
    /// </summary>
    [Fact]
    public void CliSubsystem_FixFlow_DryRun_ShowsDiffLeavesFileAndExitsOne()
    {
        // Arrange: a file with a problem that a fix repairs
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        var path = sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: run the fix as a dry run
        var exitCode = LintSandbox.Run("--fix", "--dry-run", "a.yaml");

        // Assert: the diff is printed, the file is as it was, and the exit code says that a change is pending
        Assert.Equal(1, exitCode);
        Assert.Contains("a.yaml: would fix 1 problem (trailing-spaces 1)", sandbox.Output);
        Assert.Contains("+++ b/a.yaml", sandbox.Output);
        Assert.Equal(LintSandbox.TrailingSpacesYaml, File.ReadAllText(path));
    }

    /// <summary>
    ///     Test that the JSON report of a fix run states the fix and keeps the shape of a lint report.
    /// </summary>
    [Fact]
    public void CliSubsystem_FixFlow_JsonFormat_ReportsFixAndProblemsInOneObject()
    {
        // Arrange: a file with a fixable problem and one that no fix repairs
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        sandbox.Write("a.yaml", "---\nkey: value\u0020\nother: &" + new string('a', 96) + " 1\n");

        // Act: fix the file and report as JSON
        var exitCode = LintSandbox.Run("--fix", "-f", "json", "a.yaml");

        // Assert: one JSON object with the summary, the fix, and the remaining problem
        Assert.Equal(1, exitCode);
        using var document = JsonDocument.Parse(sandbox.Output);
        var root = document.RootElement;
        Assert.Equal(1, root.GetProperty("summary").GetProperty("errors").GetInt32());
        Assert.Equal(1, root.GetProperty("fix").GetProperty("applied").GetInt32());
        var problem = Assert.Single(root.GetProperty("problems").EnumerateArray());
        Assert.Equal("line-length", problem.GetProperty("rule").GetString());
        Assert.False(problem.GetProperty("fixable").GetBoolean());
    }

    /// <summary>
    ///     Test that a usage error of the fix options is reported with exit code 1 before any file is read.
    /// </summary>
    /// <param name="first">The first argument.</param>
    /// <param name="second">The second argument.</param>
    /// <param name="message">The part of the message that names the problem.</param>
    [Theory]
    [InlineData("--dry-run", "a.yaml", "--dry-run can only be used together with --fix")]
    [InlineData("--fix", "--list-files", "--fix and --list-files cannot be used together")]
    public void CliSubsystem_InvalidArgs_FixOptionMisuse_ReportsErrorAndExitsOne(string first, string second, string message)
    {
        // Arrange: a file that a fix would change if the command line were accepted
        using var sandbox = new LintSandbox();
        var path = sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: run the tool with the misused options
        var exitCode = Program.Main([first, second]);

        // Assert: the usage error is on stderr, nothing was printed or written
        Assert.Equal(1, exitCode);
        Assert.Contains($"Error: {message}", sandbox.Error);
        Assert.Equal(string.Empty, sandbox.Output);
        Assert.Equal(LintSandbox.TrailingSpacesYaml, File.ReadAllText(path));
    }

    /// <summary>
    ///     Test that a fix run honors the configuration: a disabled rule, an ignored file, and a directive that
    ///     disables a rule for a line keep their problems.
    /// </summary>
    [Fact]
    public void CliSubsystem_FixFlow_Configuration_LimitsTheFix()
    {
        // Arrange: a configuration that disables one rule and ignores one file, a file with a problem of the
        // disabled rule, one that a directive protects, and one that is fixed, and an ignored file with a problem
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "---\nextends: default\nrules:\n  comments: disable\nignore: |\n  skipped.yaml\n");
        const string protectedLine = "keep: 1  # yamllint disable-line rule:trailing-spaces\u0020\u0020\n";
        var path = sandbox.Write("a.yaml", $"---\n{protectedLine}fix: 2\u0020\u0020\n#note\n");
        var skipped = sandbox.Write("skipped.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: fix the working directory
        var exitCode = LintSandbox.Run("--fix");

        // Assert: only the problem that the configuration enables and the directive allows was fixed
        Assert.Equal(0, exitCode);
        Assert.Equal($"---\n{protectedLine}fix: 2\n#note\n", File.ReadAllText(path));
        Assert.Equal(LintSandbox.TrailingSpacesYaml, File.ReadAllText(skipped));
        Assert.Contains("a.yaml: fixed 1 problem (trailing-spaces 1)", sandbox.Output);
        Assert.DoesNotContain("skipped.yaml", sandbox.Output);
    }

    /// <summary>
    ///     Test that a file with a syntax error is not changed, and that the error is reported with exit code 1.
    /// </summary>
    [Fact]
    public void CliSubsystem_FixFlow_SyntaxError_LeavesFileAndExitsOne()
    {
        // Arrange: an unclosed flow sequence and a trailing space that a fix would repair in a valid file
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        const string text = "---\nkey: [unclosed   \n";
        var path = sandbox.Write("a.yaml", text);

        // Act: fix the file
        var exitCode = LintSandbox.Run("--fix", "a.yaml");

        // Assert: the file is as it was, and the syntax error is reported
        Assert.Equal(1, exitCode);
        Assert.Equal(text, File.ReadAllText(path));
        Assert.Contains("(syntax)", sandbox.Output);
        Assert.DoesNotContain("Fixed", sandbox.Output);
    }

    /// <summary>
    ///     Test that a missing path is a failure on stderr while the other paths are still fixed.
    /// </summary>
    [Fact]
    public void CliSubsystem_FixFlow_MissingPath_ReportsFailureAndFixesOtherPaths()
    {
        // Arrange: a file with a problem and a path that does not exist
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        var path = sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: fix both paths
        var exitCode = LintSandbox.Run("--fix", "missing.yaml", "a.yaml");

        // Assert: the failure is on stderr, the exit code is 1, and the other file is fixed
        Assert.Equal(1, exitCode);
        Assert.Contains("missing.yaml", sandbox.Error);
        Assert.Equal(LintSandbox.CleanYaml, File.ReadAllText(path));
    }

    /// <summary>
    ///     Test that a refused fix is a note on stderr that does not change the exit code of the remaining problems.
    /// </summary>
    [Fact]
    public void CliSubsystem_FixFlow_RefusedFix_ReportsNoteAndKeepsExitCode()
    {
        // Arrange: two documents, where the second marker is forbidden and cannot be removed
        using var sandbox = new LintSandbox();
        var path = sandbox.Write("a.yaml", "a: 1\n---\nb: 2\n");

        // Act: fix the file with a configuration that forbids the document start marker
        var exitCode = LintSandbox.Run("--fix", "-d", "{extends: default, rules: {document-start: {present: false}}}", "a.yaml");

        // Assert: the note names the position and the rule, the warning that remains does not fail the run, and
        // the file is as it was
        Assert.Equal(0, exitCode);
        Assert.Contains("a.yaml:2:1: not fixed (document-start):", sandbox.Error);
        Assert.Contains("(document-start)", sandbox.Output);
        Assert.Equal("a: 1\n---\nb: 2\n", File.ReadAllText(path));
    }

    /// <summary>
    ///     Test that the exit code of a fix run follows the warnings that remain, the strict mode, and the option
    ///     that hides warnings.
    /// </summary>
    [Fact]
    public void CliSubsystem_FixFlow_RemainingWarnings_ExitCodeFollowsStrictAndNoWarnings()
    {
        // Arrange: a configuration that makes long lines warnings, and a file with a fixable problem and an anchor
        // too long to wrap
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\nrules:\n  line-length:\n    level: warning\n");
        sandbox.Write("a.yaml", "---\nkey: value\u0020\u0020\nother: &" + new string('a', 96) + " 1\n");

        // Act: fix without strict, then with strict, then with strict and no warnings
        var lenient = LintSandbox.Run("--fix", "a.yaml");
        var lenientOutput = sandbox.Output;
        var strict = LintSandbox.Run("--fix", "-s", "a.yaml");
        var strictOutput = sandbox.Output[lenientOutput.Length..];
        var hidden = LintSandbox.Run("--fix", "-s", "--no-warnings", "a.yaml");
        var hiddenOutput = sandbox.Output[(lenientOutput.Length + strictOutput.Length)..];

        // Assert: 0, 2, and 0; the warning is reported unless hidden
        Assert.Equal(0, lenient);
        Assert.Contains("Fixed 1 problem in 1 file.", lenientOutput);
        Assert.Contains("(line-length)", lenientOutput);
        Assert.Equal(2, strict);
        Assert.Contains("(line-length)", strictOutput);
        Assert.Equal(0, hidden);
        Assert.Equal(string.Empty, hiddenOutput);
    }

    /// <summary>
    ///     Test that a canceled fix run is a failure with exit code 1 and changes no file.
    /// </summary>
    [Fact]
    public void CliSubsystem_CancellationFlow_CanceledFixRun_ReportsFailureAndExitsOne()
    {
        // Arrange: a file with a problem and a token that is already canceled
        using var sandbox = new LintSandbox();
        var path = sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);
        using var context = Context.Create(["--fix", "a.yaml"]);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        // Act: run the program with the canceled token
        Program.RunWithCancellation(context, cancellation.Token);

        // Assert: the cancellation is reported on stderr, the run failed, and the file is as it was
        Assert.Equal(1, context.ExitCode);
        Assert.Contains("canceled", sandbox.Error);
        Assert.Equal(LintSandbox.TrailingSpacesYaml, File.ReadAllText(path));
    }
}
