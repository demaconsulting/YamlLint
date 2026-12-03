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
using DemaConsulting.YamlLint.Tool.SelfTest;
using DemaConsulting.YamlLint.Tool.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tool.Tests;

/// <summary>
///     Unit tests for the Validation class.
/// </summary>
[Collection("Sequential")]
public class ValidationTests
{
    /// <summary>
    ///     Test that Run throws ArgumentNullException when context is null.
    /// </summary>
    [Fact]
    public void Validation_Run_NullContext_ThrowsArgumentNullException()
    {
        // Arrange: setup test conditions
        // No setup required — null is the input under test.

        // Act & Assert: invoke Run with null context and verify ArgumentNullException is thrown
        Assert.Throws<ArgumentNullException>(() => Validation.Run(null!));
    }

    /// <summary>
    ///     Test that Run prints a summary containing total, passed, and failed counts.
    /// </summary>
    [Fact]
    public void Validation_Run_WithSilentContext_PrintsSummary()
    {
        // Arrange: setup unique log file path to capture silent context output
        var logFile = Path.Combine(Path.GetTempPath(), $"validation_test_{Guid.NewGuid()}.log");
        try
        {
            using (var context = Context.Create(["--silent", "--log", logFile]))
            {
                // Act: run validation with silent context and log file
                Validation.Run(context);
            }

            // Assert: verify the summary lines are written to the log file with the counts of the self-tests
            var logContent = File.ReadAllText(logFile).ReplaceLineEndings("\n");
            Assert.Contains("\nTotal Tests: 6\nPassed: 6\nFailed: 0\n", logContent);

            // Assert: every row of the header table (including the Time Stamp row) has the same width
            var rows = logContent.Split('\n').Where(line => line.StartsWith("| ", StringComparison.Ordinal)).ToList();
            Assert.Contains(rows, row => row.StartsWith("| Time Stamp ", StringComparison.Ordinal));
            Assert.Single(rows.Select(row => row.Length).Distinct());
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
    ///     Test that the header table is sized to its longest value so every row has the same width.
    /// </summary>
    [Fact]
    public void Validation_FormatInformationTable_LongValues_AllRowsSameWidth()
    {
        // Arrange: values both shorter and much longer than the previous fixed column width
        var longValue = new string('x', 120);

        // Act: format the table
        var lines = Validation.FormatInformationTable(
        [
            ("Tool Version", "1.0.0"),
            ("OS Version", longValue),
            ("Machine Name", "a|b\r\nc")
        ]);

        // Assert: heading, separator and three data rows all have the same width and contain the full long value
        Assert.Equal(5, lines.Count);
        Assert.Single(lines.Select(line => line.Length).Distinct());
        Assert.Contains(lines, line => line.Contains(longValue, StringComparison.Ordinal));
        Assert.Contains(lines, line => line.StartsWith("| Machine Name | a\\|b  c ", StringComparison.Ordinal));
        Assert.StartsWith("| :-", lines[1], StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that Run exits with code zero when all self-validation tests pass.
    /// </summary>
    [Fact]
    public void Validation_Run_WithSilentContext_ExitCodeIsZero()
    {
        // Arrange: create silent context for validation run
        using var context = Context.Create(["--silent"]);

        // Act: run validation with silent context
        Validation.Run(context);

        // Assert: verify exit code is zero indicating successful validation
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test that Run writes a valid TRX file when the results path ends with .trx.
    /// </summary>
    [Fact]
    public void Validation_Run_WithTrxResultsFile_WritesTrxFile()
    {
        // Arrange: setup TRX file path for test results output
        var trxFile = Path.Combine(Path.GetTempPath(), $"validation_test_{Guid.NewGuid()}.trx");
        try
        {
            using var context = Context.Create(["--silent", "--results", trxFile]);

            // Act: run validation with TRX results output
            Validation.Run(context);

            // Assert: verify the TRX file is created, parses, and holds a passed result for every self-test
            Assert.True(File.Exists(trxFile));
            ResultsFileAssert.AssertTrx(trxFile);
        }
        finally
        {
            if (File.Exists(trxFile))
            {
                File.Delete(trxFile);
            }
        }
    }

    /// <summary>
    ///     Test that Run writes a valid JUnit XML file when the results path ends with .xml.
    /// </summary>
    [Fact]
    public void Validation_Run_WithXmlResultsFile_WritesXmlFile()
    {
        // Arrange: setup XML file path for JUnit results output
        var xmlFile = Path.Combine(Path.GetTempPath(), $"validation_test_{Guid.NewGuid()}.xml");
        try
        {
            using var context = Context.Create(["--silent", "--results", xmlFile]);

            // Act: run validation with XML results output  
            Validation.Run(context);

            // Assert: verify the XML file is created, parses, and holds a passed test case for every self-test
            Assert.True(File.Exists(xmlFile));
            ResultsFileAssert.AssertJUnit(xmlFile);
        }
        finally
        {
            if (File.Exists(xmlFile))
            {
                File.Delete(xmlFile);
            }
        }
    }

    /// <summary>
    ///     Test that Run reports the lint test that finds problems as passed.
    /// </summary>
    [Fact]
    public void Validation_Run_LintDetectsProblems_ReportsPassed()
    {
        // Arrange: a silent context that logs the validation output
        using var log = new TemporaryLog();
        using (var context = Context.Create(["--silent", "--log", log.Path]))
        {
            // Act: run the validation suite
            Validation.Run(context);
        }

        // Assert: the test that lints a file with two problems passed
        Assert.Contains("✓ YamlLintTool_LintDetectsProblems - Passed", log.Read());
    }

    /// <summary>
    ///     Test that Run reports the lint test that accepts a clean file as passed.
    /// </summary>
    [Fact]
    public void Validation_Run_LintAcceptsCleanFile_ReportsPassed()
    {
        // Arrange: a silent context that logs the validation output
        using var log = new TemporaryLog();
        using (var context = Context.Create(["--silent", "--log", log.Path]))
        {
            // Act: run the validation suite
            Validation.Run(context);
        }

        // Assert: the test that lints a clean file passed
        Assert.Contains("✓ YamlLintTool_LintAcceptsCleanFile - Passed", log.Read());
    }

    /// <summary>
    ///     Test that Run reports the lint test that checks the configuration as passed.
    /// </summary>
    [Fact]
    public void Validation_Run_LintHonorsConfiguration_ReportsPassed()
    {
        // Arrange: a silent context that logs the validation output
        using var log = new TemporaryLog();
        using (var context = Context.Create(["--silent", "--log", log.Path]))
        {
            // Act: run the validation suite
            Validation.Run(context);
        }

        // Assert: the test that lints with a configuration and --strict passed, and none failed
        var content = log.Read();
        Assert.Contains("✓ YamlLintTool_LintHonorsConfiguration - Passed", content);
        Assert.Contains("Failed: 0", content);
    }

    /// <summary>
    ///     Test that Run reports the test that fixes problems and lints the result as passed.
    /// </summary>
    [Fact]
    public void Validation_Run_FixRepairsProblems_ReportsPassed()
    {
        // Arrange: a silent context that logs the validation output
        using var log = new TemporaryLog();
        using (var context = Context.Create(["--silent", "--log", log.Path]))
        {
            // Act: run the validation suite
            Validation.Run(context);
        }

        // Assert: the test that fixes a file and lints it again passed
        Assert.Contains("✓ YamlLintTool_FixRepairsProblems - Passed", log.Read());
    }

    /// <summary>
    ///     Test that Run writes the lint tests, with their names and outcomes, into the TRX results file.
    /// </summary>
    [Fact]
    public void Validation_Run_WithTrxResultsFile_IncludesLintTests()
    {
        // Arrange: a results file path
        var trxFile = Path.Combine(Path.GetTempPath(), $"validation_test_{Guid.NewGuid()}.trx");
        try
        {
            using var context = Context.Create(["--silent", "--results", trxFile]);

            // Act: run the validation suite with TRX output
            Validation.Run(context);

            // Assert: the parsed file names each lint test as passed and records no failed outcome
            ResultsFileAssert.AssertTrx(trxFile);
            var content = File.ReadAllText(trxFile);
            Assert.Contains("YamlLintTool_LintDetectsProblems", content);
            Assert.Contains("YamlLintTool_LintAcceptsCleanFile", content);
            Assert.Contains("YamlLintTool_LintHonorsConfiguration", content);
            Assert.Contains("YamlLintTool_FixRepairsProblems", content);
            Assert.DoesNotContain("outcome=\"Failed\"", content);
        }
        finally
        {
            if (File.Exists(trxFile))
            {
                File.Delete(trxFile);
            }
        }
    }

    /// <summary>
    ///     Test that Run does not write a results file when the extension is unsupported.
    /// </summary>
    [Fact]
    public void Validation_Run_WithUnsupportedResultsFormat_DoesNotWriteFile()
    {
        // Arrange: setup unsupported file extension and log file to capture error output
        var jsonFile = Path.Combine(Path.GetTempPath(), $"validation_test_{Guid.NewGuid()}.json");
        var logFile = Path.Combine(Path.GetTempPath(), $"validation_test_{Guid.NewGuid()}.log");
        try
        {
            using (var context = Context.Create(["--silent", "--results", jsonFile, "--log", logFile]))
            {
                // Act: run validation with unsupported results file extension
                Validation.Run(context);

                // Assert context state while still valid: no results file and non-zero exit code
                Assert.False(File.Exists(jsonFile));
                Assert.Equal(1, context.ExitCode);
            }

            // Assert log content after disposal to ensure the log writer has been closed and flushed
            Assert.True(File.Exists(logFile));
            var logContent = File.ReadAllText(logFile);
            Assert.Contains("Unsupported results file format", logContent);
        }
        finally
        {
            if (File.Exists(jsonFile))
            {
                File.Delete(jsonFile);
            }

            if (File.Exists(logFile))
            {
                File.Delete(logFile);
            }
        }
    }

    /// <summary>
    ///     Test that Run creates the missing folder of the results file and writes the file.
    /// </summary>
    [Fact]
    public void Validation_Run_ResultsFileInMissingDirectory_CreatesFolderAndWritesFile()
    {
        // Arrange: a results path two levels below a folder that does not exist
        var missing = Path.Combine(Path.GetTempPath(), $"validation_test_{Guid.NewGuid()}");
        var resultsFile = Path.Combine(missing, "sub", "results.trx");
        try
        {
            using (var context = Context.Create(["--silent", "--results", resultsFile]))
            {
                // Act: run validation, which must create the folder first
                Validation.Run(context);

                // Assert: the run succeeded
                Assert.Equal(0, context.ExitCode);
            }

            // Assert: the results file was written into the new folder
            Assert.True(File.Exists(resultsFile));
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
    ///     Test that Run reports an error and fails when the folder of the results file cannot be created.
    /// </summary>
    [Fact]
    public void Validation_Run_ResultsFolderIsFile_ReportsErrorAndExitsOne()
    {
        // Arrange: a file that stands where the folder of the results file must be, and a log to capture the error
        var blockingFile = Path.Combine(Path.GetTempPath(), $"validation_test_{Guid.NewGuid()}.txt");
        File.WriteAllText(blockingFile, "not a folder");
        var resultsFile = Path.Combine(blockingFile, "results.trx");
        using var log = new TemporaryLog();
        try
        {
            using (var context = Context.Create(["--silent", "--results", resultsFile, "--log", log.Path]))
            {
                // Act: run validation, which cannot write the results
                Validation.Run(context);

                // Assert: no file exists and the run failed
                Assert.False(File.Exists(resultsFile));
                Assert.Equal(1, context.ExitCode);
            }

            // Assert: the log names the failure once, with a single 'Error:' prefix
            var text = log.Read();
            Assert.Contains("Error: Failed to write results file", text);
            Assert.DoesNotContain("Error: Error:", text);
        }
        finally
        {
            File.Delete(blockingFile);
        }
    }

    /// <summary>
    ///     A log file path in the temporary folder that is deleted when disposed.
    /// </summary>
    private sealed class TemporaryLog : IDisposable
    {
        /// <summary>
        ///     Gets the path of the log file.
        /// </summary>
        public string Path { get; } =
            System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"validation_test_{Guid.NewGuid()}.log");

        /// <summary>
        ///     Reads the text that was written to the log file.
        /// </summary>
        /// <returns>The content of the log file.</returns>
        public string Read() => File.ReadAllText(Path);

        /// <summary>
        ///     Deletes the log file.
        /// </summary>
        public void Dispose()
        {
            if (File.Exists(Path))
            {
                File.Delete(Path);
            }
        }
    }
}
