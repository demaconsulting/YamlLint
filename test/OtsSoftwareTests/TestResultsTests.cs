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

using System.Xml.Linq;
using DemaConsulting.TestResults;
using DemaConsulting.TestResults.IO;
using TestResultCollection = DemaConsulting.TestResults.TestResults;
using TestResultEntry = DemaConsulting.TestResults.TestResult;

namespace OtsSoftwareTests;

/// <summary>
///     Integration tests of the TestResults OTS package: they pin the serialization of test results to the TRX
///     and JUnit XML formats that the self-validation of the tool relies on to write its results file, so that a
///     library update that changes the output is noticed.
/// </summary>
public class TestResultsTests
{
    /// <summary>
    ///     The message of the failed test result.
    /// </summary>
    private const string FailureMessage = "expected exit code 1 but was 0";

    /// <summary>
    ///     Creates a collection with one passed and one failed result, as the self-validation builds them.
    /// </summary>
    /// <returns>The test results.</returns>
    private static TestResultCollection CreateResults()
    {
        var results = new TestResultCollection { Name = "OTS Test Run" };
        results.Results.Add(new TestResultEntry
        {
            Name = "Validation_Passes",
            ClassName = "Validation",
            CodeBase = "YamlLintTool",
            Outcome = TestOutcome.Passed,
            Duration = TimeSpan.FromMilliseconds(12)
        });
        results.Results.Add(new TestResultEntry
        {
            Name = "Validation_Fails",
            ClassName = "Validation",
            CodeBase = "YamlLintTool",
            Outcome = TestOutcome.Failed,
            Duration = TimeSpan.FromMilliseconds(34),
            ErrorMessage = FailureMessage
        });
        return results;
    }

    /// <summary>
    ///     Validates that the TRX serializer writes well-formed TRX XML with one result for each test, in order, with
    ///     its name and outcome, and the message of the failed test.
    /// </summary>
    [Fact]
    public void TestResults_TrxSerializer_PassedAndFailedResults_WritesNamesOutcomesAndMessage()
    {
        // Arrange: one passed and one failed test result
        var results = CreateResults();

        // Act: serialize to TRX and parse the XML, which fails for a malformed document
        var trx = TrxSerializer.Serialize(results);
        var root = XDocument.Parse(trx).Root!;
        var written = root.Descendants().Where(e => e.Name.LocalName == "UnitTestResult").ToList();

        // Assert: the root is a test run, and each result has the name and the outcome of its test
        Assert.Equal("TestRun", root.Name.LocalName);
        Assert.Equal(["Validation_Passes", "Validation_Fails"], written.Select(r => (string?)r.Attribute("testName")));
        Assert.Equal(["Passed", "Failed"], written.Select(r => (string?)r.Attribute("outcome")));
        Assert.Contains(
            root.Descendants().Where(e => e.Name.LocalName == "Message"),
            message => message.Value.Contains(FailureMessage, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that a TRX document that the serializer wrote is read back with the same tests and outcomes.
    /// </summary>
    [Fact]
    public void TestResults_TrxSerializer_RoundTrip_ReadsBackNamesAndOutcomes()
    {
        // Arrange: the TRX text of a passed and a failed result
        var trx = TrxSerializer.Serialize(CreateResults());

        // Act: read the TRX text back and identify its format
        var read = TrxSerializer.Deserialize(trx);

        // Assert: the tests and outcomes survive the round trip, and the format is recognized as TRX
        Assert.Equal(["Validation_Passes", "Validation_Fails"], read.Results.Select(r => r.Name));
        Assert.Equal([TestOutcome.Passed, TestOutcome.Failed], read.Results.Select(r => r.Outcome));
        Assert.Equal(TestResultFormat.Trx, Serializer.Identify(trx));
    }

    /// <summary>
    ///     Validates that the JUnit serializer writes well-formed JUnit XML with one test case for each test, in order,
    ///     with its name, a failure element for the failed test, and counts in the test suite.
    /// </summary>
    [Fact]
    public void TestResults_JUnitSerializer_PassedAndFailedResults_WritesCasesFailureAndCounts()
    {
        // Arrange: one passed and one failed test result
        var results = CreateResults();

        // Act: serialize to JUnit XML and parse it, which fails for a malformed document
        var junit = JUnitSerializer.Serialize(results);
        var root = XDocument.Parse(junit).Root!;
        var cases = root.Descendants("testcase").ToList();
        var suite = Assert.Single(root.Elements("testsuite"));

        // Assert: the root holds the cases in order, only the failed case has a failure with the message, and the
        // suite counts the tests and the failure
        Assert.Equal("testsuites", root.Name.LocalName);
        Assert.Equal(["Validation_Passes", "Validation_Fails"], cases.Select(c => (string?)c.Attribute("name")));
        Assert.Empty(cases[0].Elements("failure"));
        Assert.Contains(FailureMessage, cases[1].Element("failure")!.ToString(), StringComparison.Ordinal);
        Assert.Equal(2, (int)suite.Attribute("tests")!);
        Assert.Equal(1, (int)suite.Attribute("failures")!);
    }

    /// <summary>
    ///     Validates that a JUnit document that the serializer wrote is read back with the same tests and outcomes.
    /// </summary>
    [Fact]
    public void TestResults_JUnitSerializer_RoundTrip_ReadsBackNamesAndOutcomes()
    {
        // Arrange: the JUnit text of a passed and a failed result
        var junit = JUnitSerializer.Serialize(CreateResults());

        // Act: read the JUnit text back and identify its format
        var read = JUnitSerializer.Deserialize(junit);

        // Assert: the tests and outcomes survive the round trip, and the format is recognized as JUnit
        Assert.Equal(["Validation_Passes", "Validation_Fails"], read.Results.Select(r => r.Name));
        Assert.Equal([TestOutcome.Passed, TestOutcome.Failed], read.Results.Select(r => r.Outcome));
        Assert.Equal(TestResultFormat.JUnit, Serializer.Identify(junit));
    }
}
