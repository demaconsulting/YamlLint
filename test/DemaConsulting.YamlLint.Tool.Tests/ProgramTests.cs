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
///     Unit tests for the Program class.
/// </summary>
[Collection("Sequential")]
public class ProgramTests
{
    /// <summary>
    ///     Test that Run with version flag displays version only.
    /// </summary>
    [Fact]
    public void Program_Run_WithVersionFlag_DisplaysVersionOnly()
    {
        // Arrange: setup test conditions
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["--version"]);

            // Act: execute the operation being tested
            Program.Run(context);

            // Assert: verify expected behavior
            var output = outWriter.ToString();
            Assert.Contains(Program.Version, output);
            Assert.DoesNotContain("Copyright", output);
            Assert.DoesNotContain("YamlLint Tool version", output);
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run with help flag displays usage information.
    /// </summary>
    [Fact]
    public void Program_Run_WithHelpFlag_DisplaysUsageInformation()
    {
        // Arrange: setup test conditions
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["--help"]);

            // Act: execute the operation being tested
            Program.Run(context);

            // Assert: verify expected behavior
            var output = outWriter.ToString();
            Assert.Contains("Usage:", output);
            Assert.Contains("Options:", output);
            Assert.Contains("--version", output);
            Assert.Contains("--help", output);
            Assert.Contains($"{HelpCommand.ToolName} help [topic]", output);
            Assert.EndsWith(HelpCommand.Default.Footer, output.TrimEnd());
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run with help flag names the tool package, the local and the global install, and the packages
    ///     and tools that must not be installed instead.
    /// </summary>
    [Fact]
    public void Program_Run_WithHelpFlag_NamesToolPackageAndInstallCommands()
    {
        // Arrange: setup test conditions
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["--help"]);

            // Act: execute the operation being tested
            Program.Run(context);

            // Assert: the banner and the usage name the package, and the usage has the install commands
            var output = outWriter.ToString();
            Assert.Contains("NuGet package: DemaConsulting.YamlLint.Tool (command: yamllint)", output);
            Assert.Contains("dotnet new tool-manifest", output);
            Assert.Contains("dotnet tool install DemaConsulting.YamlLint.Tool", output);
            Assert.Contains("dotnet tool install --global DemaConsulting.YamlLint.Tool", output);
            Assert.Contains("DemaConsulting.YamlLint is the library, not the tool.", output);
            Assert.Contains("'pip install yamllint' is Python's yamllint", output);
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run with validate flag runs validation.
    /// </summary>
    [Fact]
    public void Program_Run_WithValidateFlag_RunsValidation()
    {
        // Arrange: setup test conditions
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["--validate"]);

            // Act: execute the operation being tested
            Program.Run(context);

            // Assert: verify expected behavior
            var output = outWriter.ToString();
            Assert.Contains("Total Tests:", output);
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run with no arguments lints the current directory and prints no banner.
    /// </summary>
    [Fact]
    public void Program_Run_NoArguments_LintsCurrentDirectoryWithoutBanner()
    {
        // Arrange: a temporary working directory with one file that has a problem
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: execute the operation being tested
        var exitCode = LintSandbox.Run();

        // Assert: the problem is reported without banner, and the exit code is 1
        Assert.Equal(1, exitCode);
        Assert.Contains("(trailing-spaces)", sandbox.Output);
        Assert.DoesNotContain("YamlLint Tool version", sandbox.Output);
        Assert.DoesNotContain("Copyright", sandbox.Output);
    }

    /// <summary>
    ///     Test that Run with no arguments in a clean directory prints nothing at all.
    /// </summary>
    [Fact]
    public void Program_Run_NoArgumentsInCleanDirectory_PrintsNothingAndSucceeds()
    {
        // Arrange: a temporary working directory with a clean file
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "---\nextends: default\n");
        sandbox.Write("a.yaml", LintSandbox.CleanYaml);

        // Act: execute the operation being tested
        var exitCode = LintSandbox.Run();

        // Assert: no output, exit code 0
        Assert.Equal(0, exitCode);
        Assert.Equal(string.Empty, sandbox.Output);
        Assert.Equal(string.Empty, sandbox.Error);
    }

    /// <summary>
    ///     Test that Run with help lists the lint options and the paths usage.
    /// </summary>
    [Fact]
    public void Program_Run_WithHelpFlag_ListsLintOptions()
    {
        // Arrange: capture console output
        using var sandbox = new LintSandbox();

        // Act: execute the operation being tested
        var exitCode = LintSandbox.Run("--help");

        // Assert: the usage names paths and every lint option, and the banner is printed
        Assert.Equal(0, exitCode);
        Assert.Contains("[options] [paths...]", sandbox.Output);
        foreach (var option in new[] { "--config", "--config-data", "--format", "--strict", "--no-warnings", "--list-files", "--fix", "--unsafe-fixes", "--dry-run" })
        {
            Assert.Contains(option, sandbox.Output);
        }

        // The usage names the legacy alias of --results as well as the option itself
        Assert.Contains("--results, --result <file>", sandbox.Output);
        Assert.Contains("Copyright", sandbox.Output);
        Assert.Contains("Exit codes: 0 no errors, 1 errors or failures, 2 warnings only with --strict.", sandbox.Output);
    }

    /// <summary>
    ///     Test that Main returns the lint exit codes 0, 1, and 2.
    /// </summary>
    /// <param name="content">The text of the file to lint.</param>
    /// <param name="args">The extra arguments.</param>
    /// <param name="expected">The expected exit code.</param>
    [Theory]
    [InlineData(LintSandbox.CleanYaml, "", 0)]
    [InlineData(LintSandbox.TrailingSpacesYaml, "", 1)]
    [InlineData("key: value\nlong: ----------------------------------------------------------------------------\n", "--strict", 2)]
    public void Program_Main_LintFile_ReturnsLintExitCode(string content, string args, int expected)
    {
        // Arrange: a file, and a configuration that makes long lines warnings
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\nrules:\n  line-length:\n    level: warning\n    max: 40\n");
        sandbox.Write("a.yaml", content);
        var arguments = args.Length == 0 ? new[] { "a.yaml" } : new[] { args, "a.yaml" };

        // Act: execute the operation being tested
        var exitCode = Program.Main(arguments);

        // Assert: the exit code is the one of the lint outcome
        Assert.Equal(expected, exitCode);
    }

    /// <summary>
    ///     Test that Main returns the fix exit codes: 0 when nothing remains, 1 for a dry run that would change a
    ///     file or for a problem that remains, 2 for warnings that remain with strict mode.
    /// </summary>
    /// <param name="content">The text of the file to fix.</param>
    /// <param name="args">The extra arguments.</param>
    /// <param name="expected">The expected exit code.</param>
    /// <param name="expectedContent">The text of the file after the run.</param>
    [Theory]
    [InlineData(LintSandbox.CleanYaml, "", 0, LintSandbox.CleanYaml)]
    [InlineData(LintSandbox.TrailingSpacesYaml, "", 0, LintSandbox.CleanYaml)]
    [InlineData(LintSandbox.TrailingSpacesYaml, "--dry-run", 1, LintSandbox.TrailingSpacesYaml)]
    public void Program_Main_FixFile_ReturnsFixExitCode(string content, string args, int expected, string expectedContent)
    {
        // Arrange: a file and a configuration
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        var path = sandbox.Write("a.yaml", content);
        string[] arguments = args.Length == 0 ? ["--fix", "a.yaml"] : ["--fix", args, "a.yaml"];

        // Act: execute the operation being tested
        var exitCode = Program.Main(arguments);

        // Assert: the exit code is the one of the fix outcome, and the file is as the mode requires
        Assert.Equal(expected, exitCode);
        Assert.Equal(expectedContent, File.ReadAllText(path));
    }

    /// <summary>
    ///     Test that Main returns 1 after a fix when a problem remains that no fix repairs.
    /// </summary>
    [Fact]
    public void Program_Main_FixFileWithRemainingError_ReturnsOne()
    {
        // Arrange: an anchor that is too long to wrap, and a problem that a fix repairs
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        var path = sandbox.Write("a.yaml", "---\nkey: value\u0020\nother: &" + new string('a', 96) + " 1\n");

        // Act: execute the operation being tested
        var exitCode = Program.Main(["--fix", "a.yaml"]);

        // Assert: the long line remains and fails the run, and the fixable problem is fixed
        Assert.Equal(1, exitCode);
        Assert.Equal("---\nkey: value\nother: &" + new string('a', 96) + " 1\n", File.ReadAllText(path));
    }

    /// <summary>
    ///     Test that a fix run with a canceled token reports the cancellation and does not change the file.
    /// </summary>
    [Fact]
    public void Program_RunWithCancellation_CanceledFixRun_ReportsFixCancellationAndKeepsFile()
    {
        // Arrange: a file with a problem, and a token canceled the way Ctrl+C cancels it
        using var sandbox = new LintSandbox();
        var path = sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);
        using var context = Context.Create(["--fix", "a.yaml"]);
        using var cancellation = new CancellationTokenSource();
        Program.RequestCancellation(cancellation, _ => { });

        // Act: run the program with that token
        Program.RunWithCancellation(context, cancellation.Token);

        // Assert: the cancellation is reported as the fix run's, the run failed, and the file is as it was
        Assert.Equal(1, context.ExitCode);
        Assert.Contains("The fix run was canceled.", sandbox.Error);
        Assert.Equal(LintSandbox.TrailingSpacesYaml, File.ReadAllText(path));
    }

    /// <summary>
    ///     Test that version property returns non-empty version string.
    /// </summary>
    [Fact]
    public void Program_Version_ReturnsNonEmptyString()
    {
        // Act: execute the operation being tested
        var version = Program.Version;

        // Assert: verify expected behavior
        Assert.False(string.IsNullOrWhiteSpace(version));
    }

    /// <summary>
    ///     Test that Main with invalid arguments returns non-zero exit code.
    /// </summary>
    [Fact]
    public void Program_Main_WithInvalidArgs_ReturnsNonZeroExitCode()
    {
        // Arrange: redirect stderr to suppress error output during test
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);

            // Act: invoke Main with an invalid argument
            var result = Program.Main(["--invalid-argument"]);

            // Assert: invalid arguments produce a non-zero exit code
            Assert.Equal(1, result);
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Main answers the help verb from the help cards before the options are parsed.
    /// </summary>
    [Fact]
    public void Program_Main_WithHelpVerb_PrintsHelpIndex()
    {
        // Arrange: capture console output
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);

            // Act: invoke Main with the help verb, which is not an option
            var result = Program.Main(["help"]);

            // Assert: the topic index is printed without the banner, and the exit code is success
            var output = outWriter.ToString();
            Assert.Equal(0, result);
            Assert.Contains($"Help topics ({HelpCommand.ToolName} help <topic>):", output);
            foreach (var topic in HelpCommand.RootCardIds)
            {
                Assert.Matches($@"(?m)^[ \t]*{topic}[ \t]{{2,}}\S", output);
            }
            Assert.DoesNotContain("Copyright", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run with short version flag -v displays version.
    /// </summary>
    [Fact]
    public void Program_Run_WithShortVersionFlag_DisplaysVersion()
    {
        // Arrange: setup test conditions
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["-v"]);

            // Act: execute the operation being tested
            Program.Run(context);

            // Assert: verify expected behavior
            var output = outWriter.ToString();
            Assert.Contains(Program.Version, output);
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run with short help flag -h displays usage.
    /// </summary>
    [Fact]
    public void Program_Run_WithShortHelpFlag_DisplaysUsage()
    {
        // Arrange: setup test conditions
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["-h"]);

            // Act: execute the operation being tested
            Program.Run(context);

            // Assert: verify expected behavior
            var output = outWriter.ToString();
            Assert.Contains("Usage:", output);
            Assert.Contains("Options:", output);
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run with short help flag -? displays usage.
    /// </summary>
    [Fact]
    public void Program_Run_WithQuestionMarkFlag_DisplaysUsage()
    {
        // Arrange: setup test conditions
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["-?"]);

            // Act: execute the operation being tested
            Program.Run(context);

            // Assert: verify expected behavior
            var output = outWriter.ToString();
            Assert.Contains("Usage:", output);
            Assert.Contains("Options:", output);
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that the Ctrl+C handler logic cancels the token and keeps the process alive.
    /// </summary>
    [Fact]
    public void Program_RequestCancellation_CancelRequested_CancelsTokenAndKeepsProcessAlive()
    {
        // Arrange: a token source and a stand-in for the Cancel property of the console event arguments
        using var cancellation = new CancellationTokenSource();
        var processCancel = false;

        // Act: raise the cancellation request as the Ctrl+C handler does
        Program.RequestCancellation(cancellation, cancel => processCancel = cancel);

        // Assert: the console is told not to end the process, and the token is canceled
        Assert.True(processCancel);
        Assert.True(cancellation.IsCancellationRequested);
    }

    /// <summary>
    ///     Test that a run with a canceled token reports the cancellation and fails with exit code 1.
    /// </summary>
    [Fact]
    public void Program_RunWithCancellation_CanceledToken_ReportsCancellationAndExitsOne()
    {
        // Arrange: a file to lint, and a token canceled the way Ctrl+C cancels it
        using var sandbox = new LintSandbox();
        sandbox.Write("a.yaml", LintSandbox.CleanYaml);
        using var context = Context.Create(["a.yaml"]);
        using var cancellation = new CancellationTokenSource();
        Program.RequestCancellation(cancellation, _ => { });

        // Act: run the program with that token
        Program.RunWithCancellation(context, cancellation.Token);

        // Assert: the cancellation is reported on stderr as a failure
        Assert.Equal(1, context.ExitCode);
        Assert.Contains("canceled", sandbox.Error);
    }

    /// <summary>
    ///     Test that running the program logic without a context fails at the call.
    /// </summary>
    [Fact]
    public void Program_RunWithCancellation_NullContext_ThrowsArgumentNullException()
    {
        // Act & Assert: the context is required
        Assert.Throws<ArgumentNullException>(() => Program.RunWithCancellation(null!, CancellationToken.None));
    }

    /// <summary>
    ///     Test that the cancellation handler rejects null arguments.
    /// </summary>
    [Fact]
    public void Program_RequestCancellation_NullArguments_ThrowsArgumentNullException()
    {
        // Act & Assert: each argument is required
        using var cancellation = new CancellationTokenSource();
        Assert.Throws<ArgumentNullException>(() => Program.RequestCancellation(null!, _ => { }));
        Assert.Throws<ArgumentNullException>(() => Program.RequestCancellation(cancellation, null!));
    }

    /// <summary>
    ///     Test that Main prints an argument error as exactly 'Error: ' and the message, without a parameter name.
    /// </summary>
    [Fact]
    public void Program_Main_WithInvalidArgs_ReportsErrorWithoutParameterName()
    {
        // Arrange: capture stderr
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);

            // Act: invoke Main with an invalid argument
            var result = Program.Main(["--invalid-argument"]);

            // Assert: exit code 1 and the message carries no "(Parameter 'args')" suffix
            Assert.Equal(1, result);
            Assert.Equal("Error: Unsupported argument '--invalid-argument'", errWriter.ToString().Trim());
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Main reports a log file whose folder cannot be created as one 'Error:' line with exit code 1.
    /// </summary>
    [Fact]
    public void Program_Main_WithBlockedLogFolder_ReportsErrorAndReturnsOne()
    {
        // Arrange: a file that stands where the folder of the log file must be; capture stderr
        var blockingFile = Path.Combine(Path.GetTempPath(), $"program_test_{Guid.NewGuid()}.txt");
        File.WriteAllText(blockingFile, "not a folder");
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);

            // Act: invoke Main with a log file that cannot be created
            var result = Program.Main(["--version", "--log", Path.Combine(blockingFile, "tool.log")]);

            // Assert: Main's expected-error catch printed one 'Error:' line and returned 1
            var error = errWriter.ToString().Trim();
            Assert.Equal(1, result);
            Assert.StartsWith("Error: Failed to open log file", error);
            Assert.Single(error.Split('\n'));
        }
        finally
        {
            Console.SetError(originalError);
            File.Delete(blockingFile);
        }
    }

    /// <summary>
    ///     Test that Main reports each expected failure type raised during a run as one 'Error:' line with exit
    ///     code 1, end to end.
    /// </summary>
    /// <param name="exceptionType">The failure that standard output raises when the run writes to it.</param>
    /// <remarks>
    ///     Standard output that can no longer be written (a closed pipe, a full disk) raises the failure from
    ///     inside the run, so the failure travels the real path through <see cref="Program.Main"/>.
    /// </remarks>
    [Theory]
    [InlineData(typeof(IOException))]
    [InlineData(typeof(UnauthorizedAccessException))]
    [InlineData(typeof(FormatException))]
    [InlineData(typeof(InvalidDataException))]
    public void Program_Main_OutputFailsWithExpectedError_ReportsErrorAndReturnsOne(Type exceptionType)
    {
        // Arrange: standard output fails with the given failure; capture stderr
        var failure = (Exception)Activator.CreateInstance(exceptionType, "The output cannot be written.")!;
        var originalOut = Console.Out;
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetOut(new ThrowingWriter(failure));
            Console.SetError(errWriter);

            // Act: run a command that writes to standard output
            var result = Program.Main(["--version"]);

            // Assert: one 'Error:' line with the message, and exit code 1
            Assert.Equal(1, result);
            Assert.Equal("Error: The output cannot be written.", errWriter.ToString().Trim());
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Main reports a failure that is not expected as an unexpected error and re-throws it.
    /// </summary>
    [Fact]
    public void Program_Main_OutputFailsWithUnexpectedError_ReportsUnexpectedErrorAndRethrows()
    {
        // Arrange: standard output fails with a programming fault; capture stderr
        var originalOut = Console.Out;
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetOut(new ThrowingWriter(new NullReferenceException("A defect.")));
            Console.SetError(errWriter);

            // Act & Assert: the fault is re-thrown for the runtime and reported as unexpected
            Assert.Throws<NullReferenceException>(() => Program.Main(["--version"]));
            Assert.Equal("Unexpected error: A defect.", errWriter.ToString().Trim());
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that the classification used by Main's expected-error catch includes every argument, file, and
    ///     data failure type, including subclasses.
    /// </summary>
    [Fact]
    public void Program_IsExpectedError_ExpectedFailure_ReturnsTrue()
    {
        // Arrange: one failure of every expected kind, including IOException subclasses
        Exception[] failures =
        [
            new ArgumentException("message"),
            new InvalidOperationException("message"),
            new IOException("message"),
            new FileNotFoundException("message"),
            new DirectoryNotFoundException("message"),
            new UnauthorizedAccessException("message"),
            new FormatException("message"),
            new InvalidDataException("message")
        ];

        // Act & Assert: each is classed as an expected error
        Assert.All(failures, failure => Assert.True(Program.IsExpectedError(failure), failure.GetType().Name));
    }

    /// <summary>
    ///     Test that a programming fault is not classed as an expected error.
    /// </summary>
    [Fact]
    public void Program_IsExpectedError_UnexpectedFailure_ReturnsFalse()
    {
        // Arrange: a failure that indicates a defect, not bad input
        var exception = new NullReferenceException("message");

        // Act: classify the failure
        var expected = Program.IsExpectedError(exception);

        // Assert: it is not classed as expected, so it stays on the unexpected-error path
        Assert.False(expected);
    }

    /// <summary>
    ///     A console writer that fails every write with a given exception, like a broken output pipe.
    /// </summary>
    /// <param name="failure">The exception every write throws.</param>
    private sealed class ThrowingWriter(Exception failure) : TextWriter
    {
        /// <inheritdoc />
        public override System.Text.Encoding Encoding => System.Text.Encoding.UTF8;

        /// <inheritdoc />
        public override void Write(char value) => throw failure;

        /// <inheritdoc />
        public override void Write(string? value) => throw failure;

        /// <inheritdoc />
        public override void WriteLine(string? value) => throw failure;
    }
}

