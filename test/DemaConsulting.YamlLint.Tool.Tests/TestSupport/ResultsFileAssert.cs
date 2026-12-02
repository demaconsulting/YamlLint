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

namespace DemaConsulting.YamlLint.Tool.Tests.TestSupport;

/// <summary>
///     Assertions that parse the results files written by the self-validation and check their content.
/// </summary>
internal static class ResultsFileAssert
{
    /// <summary>
    ///     The names of the self-tests that the validation runs, in order.
    /// </summary>
    public static readonly string[] SelfTestNames =
    [
        "YamlLintTool_VersionDisplay",
        "YamlLintTool_HelpDisplay",
        "YamlLintTool_LintDetectsProblems",
        "YamlLintTool_LintAcceptsCleanFile",
        "YamlLintTool_LintHonorsConfiguration",
        "YamlLintTool_FixRepairsProblems"
    ];

    /// <summary>
    ///     Parses a TRX file and asserts that it holds a passed result for every self-test.
    /// </summary>
    /// <param name="path">The path of the TRX file.</param>
    public static void AssertTrx(string path)
    {
        // Parse the file as XML: a malformed or truncated file fails here
        var document = XDocument.Load(path);
        var root = document.Root!;
        Assert.Equal("TestRun", root.Name.LocalName);

        var results = root.Descendants().Where(e => e.Name.LocalName == "UnitTestResult").ToList();
        Assert.Equal(SelfTestNames, results.Select(r => (string?)r.Attribute("testName")));
        Assert.All(results, r => Assert.Equal("Passed", (string?)r.Attribute("outcome")));
    }

    /// <summary>
    ///     Parses a JUnit XML file and asserts that it holds a passed test case for every self-test.
    /// </summary>
    /// <param name="path">The path of the JUnit XML file.</param>
    public static void AssertJUnit(string path)
    {
        // Parse the file as XML: a malformed or truncated file fails here
        var document = XDocument.Load(path);
        var root = document.Root!;
        Assert.Equal("testsuites", root.Name.LocalName);

        var cases = root.Descendants("testcase").ToList();
        Assert.Equal(SelfTestNames, cases.Select(c => (string?)c.Attribute("name")));
        Assert.Empty(root.Descendants("failure"));
        Assert.Empty(root.Descendants("error"));
        Assert.Empty(root.Descendants("skipped"));

        var suite = Assert.Single(root.Elements("testsuite"));
        Assert.Equal(SelfTestNames.Length, (int)suite.Attribute("tests")!);
        Assert.Equal(0, (int)suite.Attribute("failures")!);
    }
}
