// Copyright (c) DEMA Consulting
// 
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the conditions:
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
using DemaConsulting.YamlLint.Tool.SelfTest;
using DemaConsulting.YamlLint.Tool.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tool.Tests.SelfTest;

/// <summary>
///     Subsystem tests for the SelfTest subsystem covering Validation workflows.
/// </summary>
[Collection("Sequential")]
public class SelfTestSubsystemTests
{
    /// <summary>
    ///     Test that self-test subsystem can run validation workflow without result files.
    /// </summary>
    [Fact]
    public void SelfTestSubsystem_ValidationWorkflow_NoResultFiles_CompletesSuccessfully()
    {
        // Arrange: command line arguments for validation in silent mode, logging the output
        var logFile = Path.Combine(Path.GetTempPath(), $"test_{Guid.NewGuid()}.log");
        try
        {
            // Act: create context and run validation
            using (var context = Context.Create(["--validate", "--silent", "--log", logFile]))
            {
                Validation.Run(context);

                // Assert: validation completes successfully with correct flags set
                Assert.True(context.Validate, "Context should have validate flag set");
                Assert.Equal(0, context.ExitCode);
            }

            // Assert: every self-test completed as passed, and the summary counts them
            var log = File.ReadAllText(logFile).ReplaceLineEndings("\n");
            foreach (var name in ResultsFileAssert.SelfTestNames)
            {
                Assert.Contains($"✓ {name} - Passed", log);
            }

            Assert.Contains("\nTotal Tests: 6\nPassed: 6\nFailed: 0\n", log);
        }
        finally
        {
            File.Delete(logFile);
        }
    }

    /// <summary>
    ///     Test that the validation workflow runs the lint self-tests and writes them, all passed, to the results file.
    /// </summary>
    [Fact]
    public void SelfTestSubsystem_ValidationWorkflow_LintTests_PassAndAppearInResults()
    {
        // Arrange: a TRX file path and the validation command
        var trxFile = Path.Combine(Path.GetTempPath(), $"test_{Guid.NewGuid()}.trx");
        var logFile = Path.Combine(Path.GetTempPath(), $"test_{Guid.NewGuid()}.log");
        try
        {
            // Act: run the validation workflow, logging the output
            using (var context = Context.Create(["--validate", "--silent", "--log", logFile, "--results", trxFile]))
            {
                Validation.Run(context);
                Assert.Equal(0, context.ExitCode);
            }

            // Assert: each lint self-test is reported as passed and is in the parsed results file as passed
            var log = File.ReadAllText(logFile);
            ResultsFileAssert.AssertTrx(trxFile);
            var trx = File.ReadAllText(trxFile);
            foreach (var name in new[]
                     {
                         "YamlLintTool_LintDetectsProblems",
                         "YamlLintTool_LintAcceptsCleanFile",
                         "YamlLintTool_LintHonorsConfiguration",
                         "YamlLintTool_FixRepairsProblems"
                     })
            {
                Assert.Contains($"✓ {name} - Passed", log);
                Assert.Matches($"testName=\"{name}\"[^>]*outcome=\"Passed\"", trx);
            }
        }
        finally
        {
            File.Delete(trxFile);
            File.Delete(logFile);
        }
    }

    /// <summary>
    ///     Test that self-test subsystem can run validation workflow with TRX result file.
    /// </summary>
    [Fact]
    public void SelfTestSubsystem_ValidationWorkflow_WithTrxFile_GeneratesResults()
    {
        // Arrange: temporary TRX file path and validation command with results output
        var tempDir = Path.GetTempPath();
        var trxFile = Path.Combine(tempDir, $"test_{Guid.NewGuid()}.trx");
        var args = new[] { "--validate", "--silent", "--results", trxFile };

        try
        {
            // Act: create context and run validation with TRX output
            using var context = Context.Create(args);
            Validation.Run(context);

            // Assert: validation completes and generates TRX file with standard format
            Assert.True(context.Validate, "Context should have validate flag set");
            Assert.Equal(0, context.ExitCode);
            Assert.True(File.Exists(trxFile), "TRX file should be generated");
            ResultsFileAssert.AssertTrx(trxFile);
        }
        finally
        {
            // Cleanup
            if (File.Exists(trxFile))
            {
                File.Delete(trxFile);
            }
        }
    }

    /// <summary>
    ///     Test that self-test subsystem can run validation workflow with JUnit result file.
    /// </summary>
    [Fact]
    public void SelfTestSubsystem_ValidationWorkflow_WithJUnitFile_GeneratesResults()
    {
        // Arrange: temporary JUnit XML file path and validation command with results output
        var tempDir = Path.GetTempPath();
        var junitFile = Path.Combine(tempDir, $"test_{Guid.NewGuid()}.xml");
        var args = new[] { "--validate", "--silent", "--results", junitFile };

        try
        {
            // Act: create context and run validation with JUnit XML output
            using var context = Context.Create(args);
            Validation.Run(context);

            // Assert: validation completes and generates JUnit XML file with standard format
            Assert.True(context.Validate, "Context should have validate flag set");
            Assert.Equal(0, context.ExitCode);
            Assert.True(File.Exists(junitFile), "JUnit file should be generated");
            ResultsFileAssert.AssertJUnit(junitFile);
        }
        finally
        {
            // Cleanup
            if (File.Exists(junitFile))
            {
                File.Delete(junitFile);
            }
        }
    }

    /// <summary>
    ///     Test that self-test subsystem can run validation workflow with both result file formats.
    /// </summary>
    [Fact]
    public void SelfTestSubsystem_ValidationWorkflow_WithBothResultFiles_GeneratesBothResults()
    {
        // Arrange: setup validation arguments for both TRX and JUnit result file outputs
        var tempDir = Path.GetTempPath();
        var trxFile = Path.Combine(tempDir, $"test_{Guid.NewGuid()}.trx");
        var junitFile = Path.Combine(tempDir, $"test_{Guid.NewGuid()}.xml");
        var trxArgs = new[] { "--validate", "--silent", "--results", trxFile };
        var junitArgs = new[] { "--validate", "--silent", "--results", junitFile };

        try
        {
            // Act: run validation with TRX output
            using (var trxContext = Context.Create(trxArgs))
            {
                Validation.Run(trxContext);

                // Assert: verify validation completed and TRX result file was generated with standard format
                Assert.True(trxContext.Validate, "Context should have validate flag set for TRX run");
                Assert.Equal(0, trxContext.ExitCode);
                Assert.True(File.Exists(trxFile), "TRX file should be generated");
                ResultsFileAssert.AssertTrx(trxFile);
            }

            // Act: run validation with JUnit XML output
            using var junitContext = Context.Create(junitArgs);
            Validation.Run(junitContext);

            // Assert: verify validation completed and JUnit XML result file was generated with standard format
            Assert.True(junitContext.Validate, "Context should have validate flag set for JUnit run");
            Assert.Equal(0, junitContext.ExitCode);
            Assert.True(File.Exists(junitFile), "JUnit file should be generated");
            ResultsFileAssert.AssertJUnit(junitFile);
        }
        finally
        {
            // Cleanup
            if (File.Exists(trxFile))
            {
                File.Delete(trxFile);
            }

            if (File.Exists(junitFile))
            {
                File.Delete(junitFile);
            }
        }
    }

    /// <summary>
    ///     Test that self-test subsystem reports a results file whose folder cannot be created and fails the run.
    /// </summary>
    [Fact]
    public void SelfTestSubsystem_ValidationWorkflow_ResultsFolderIsFile_ReportsErrorAndFails()
    {
        // Arrange: a file that stands where the folder of the results file must be; capture stderr
        var blockingFile = Path.Combine(Path.GetTempPath(), $"test_{Guid.NewGuid()}.txt");
        File.WriteAllText(blockingFile, "not a folder");
        var resultsFile = Path.Combine(blockingFile, "results.xml");
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);

            // Act: run validation with that results file
            using var context = Context.Create(["--validate", "--silent", "--results", resultsFile]);
            Validation.Run(context);

            // Assert: the run failed and no file exists; silent mode keeps the console clean
            Assert.Equal(1, context.ExitCode);
            Assert.False(File.Exists(resultsFile));
        }
        finally
        {
            Console.SetError(originalError);
            File.Delete(blockingFile);
        }
    }

    /// <summary>
    ///     Test that self-test subsystem with unsupported results extension emits an error and does not create the file.
    /// </summary>
    [Fact]
    public void SelfTestSubsystem_ValidationWorkflow_WithUnsupportedExtension_EmitsErrorAndNoFile()
    {
        // Arrange: unsupported results file extension; capture stderr for error message assertion
        var tempDir = Path.GetTempPath();
        var badFile = Path.Combine(tempDir, $"test_{Guid.NewGuid()}.bad");
        var args = new[] { "--validate", "--results", badFile };
        var originalError = Console.Error;

        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);

            // Act: create context and run validation with unsupported extension
            using var context = Context.Create(args);
            Validation.Run(context);

            // Assert: error is reported, message identifies the format, and no file is created
            Assert.Equal(1, context.ExitCode);
            Assert.False(File.Exists(badFile), "No file should be created for unsupported extension");
            Assert.Contains(".bad", errWriter.ToString());
        }
        finally
        {
            Console.SetError(originalError);

            // Cleanup
            if (File.Exists(badFile))
            {
                File.Delete(badFile);
            }
        }
    }
}
