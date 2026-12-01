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
        sandbox.Write(".yamllint.yaml", "extends: default\n");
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
        foreach (var option in new[] { "--config", "--config-data", "--format", "--strict", "--no-warnings", "--list-files" })
        {
            Assert.Contains(option, sandbox.Output);
        }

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
            Assert.Contains($"{HelpCommand.ToolName} help {HelpCommand.RootCardIds[0]}", output);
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
}

