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

using DemaConsulting.YamlLint.Rules;
using DemaConsulting.YamlLint.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tests.Rules;

/// <summary>
///     Unit tests for <see cref="NewLinesRule"/>.
/// </summary>
public class NewLinesRuleTests
{
    /// <summary>
    ///     Creates the rule with the option <c>type</c> set, or with no options.
    /// </summary>
    /// <param name="type">The value of the option <c>type</c>, or <see langword="null"/> for no options.</param>
    /// <returns>The rule.</returns>
    private static ILintRule CreateRule(string? type)
    {
        var options = new Dictionary<string, OptionValue>();
        if (type is not null)
        {
            options["type"] = OptionValue.Text(type);
        }

        return NewLinesRule.Descriptor.Create(options).Rule!;
    }

    /// <summary>
    ///     Checks a text with the rule.
    /// </summary>
    /// <param name="type">The value of the option <c>type</c>, or <see langword="null"/> for the default.</param>
    /// <param name="text">The text of the document.</param>
    /// <returns>The findings.</returns>
    private static List<RuleFinding> Check(string? type, string text) =>
        [.. CreateRule(type).Check(SourceDocument.Create(text))];

    /// <summary>
    ///     Validates that unix is the default and that line feeds comply.
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData("unix")]
    public void NewLinesRule_Check_UnixWithLineFeeds_ReportsNothing(string? type)
    {
        // Arrange: lines that end with line feeds
        var text = Yaml.Lines("a: 1", "b: 2");

        // Act: check with the default or with unix
        var findings = Check(type, text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that unix reports a carriage return and line feed at the end of the first such line.
    /// </summary>
    [Fact]
    public void NewLinesRule_Check_UnixWithCrlf_ReportsFirstMismatch()
    {
        // Arrange: the first line ends with carriage return and line feed
        var text = Yaml.LinesCrlf("a: 1", "b: 2");

        // Act: check with the default type
        var findings = Check(null, text);

        // Assert: reported on line 1 after its last character, with the expected terminator shown
        Assert.Equal([new RuleFinding(1, 5, "wrong new line character: expected \\n")], findings);
    }

    /// <summary>
    ///     Validates that dos accepts carriage return and line feed.
    /// </summary>
    [Fact]
    public void NewLinesRule_Check_DosWithCrlf_ReportsNothing()
    {
        // Arrange: lines that end with carriage return and line feed
        var text = Yaml.LinesCrlf("a: 1", "b: 2");

        // Act: check with dos
        var findings = Check("dos", text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that dos reports a line feed alone and shows the expected terminator.
    /// </summary>
    [Fact]
    public void NewLinesRule_Check_DosWithLineFeed_ReportsMismatch()
    {
        // Arrange: lines that end with a line feed only
        var text = Yaml.Lines("a: 1", "b: 2");

        // Act: check with dos
        var findings = Check("dos", text);

        // Assert: reported on the first line with the expected terminator written with backslashes
        Assert.Equal([new RuleFinding(1, 5, "wrong new line character: expected \\r\\n")], findings);
    }

    /// <summary>
    ///     Validates that a mixed document reports only the first line that ends differently.
    /// </summary>
    [Fact]
    public void NewLinesRule_Check_MixedTerminators_ReportsOnlyFirstMismatch()
    {
        // Arrange: two correct lines, then two lines with carriage return and line feed
        var text = "a: 1\n" + "b: 2\n" + "ccc: 3\r\n" + "d: 4\r\n";

        // Act: check with unix
        var findings = Check("unix", text);

        // Assert: one finding, on line 3 after "ccc: 3"
        Assert.Equal([new RuleFinding(3, 7, "wrong new line character: expected \\n")], findings);
    }

    /// <summary>
    ///     Validates that a document without any terminator has no findings, whatever the type.
    /// </summary>
    [Theory]
    [InlineData("unix")]
    [InlineData("dos")]
    [InlineData("platform")]
    public void NewLinesRule_Check_NoTerminatorAtAll_ReportsNothing(string type)
    {
        // Arrange: a single line without a terminator, and the empty text
        var single = "a: 1";

        // Act: check both
        var singleFindings = Check(type, single);
        var emptyFindings = Check(type, string.Empty);

        // Assert: nothing is reported
        Assert.Empty(singleFindings);
        Assert.Empty(emptyFindings);
    }

    /// <summary>
    ///     Validates that an unterminated last line is not a mismatch, while an earlier mismatch still is.
    /// </summary>
    [Fact]
    public void NewLinesRule_Check_UnterminatedLastLine_IsNotMismatch()
    {
        // Arrange: correct terminators for dos, then a last line without a terminator
        var text = "a: 1\r\nb: 2";

        // Act: check with dos
        var findings = Check("dos", text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that platform expects the line terminator of the running machine.
    /// </summary>
    [Fact]
    public void NewLinesRule_Check_Platform_ExpectsEnvironmentNewLine()
    {
        // Arrange: a document with the terminator of this machine and one with the other terminator
        var native = Environment.NewLine;
        var foreign = native == "\n" ? "\r\n" : "\n";
        var good = "a: 1" + native + "b: 2" + native;
        var bad = "a: 1" + native + "b: 2" + foreign;

        // Act: check both with platform
        var goodFindings = Check("platform", good);
        var badFindings = Check("platform", bad);

        // Assert: the native one complies; the other is reported on line 2 with the native terminator shown
        Assert.Empty(goodFindings);
        var shown = native.Replace("\r", "\\r", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal);
        Assert.Equal([new RuleFinding(2, 5, $"wrong new line character: expected {shown}")], badFindings);
    }

    /// <summary>
    ///     Validates that the column counts code points.
    /// </summary>
    [Fact]
    public void NewLinesRule_Check_AstralCharacter_ColumnCountsCodePoints()
    {
        // Arrange: a line with an astral character that ends with carriage return and line feed
        var text = "a" + char.ConvertFromUtf32(0x1F600) + "\r\n";

        // Act: check with unix
        var findings = Check("unix", text);

        // Assert: two code points, so column 3
        Assert.Equal([new RuleFinding(1, 3, "wrong new line character: expected \\n")], findings);
    }

    /// <summary>
    ///     Validates that an invalid type, a type of the wrong kind, and an unknown option are all reported.
    /// </summary>
    [Fact]
    public void NewLinesRule_Create_InvalidOptions_ReportsEveryProblem()
    {
        // Arrange: an unknown type name, then a type of the wrong kind, together with an unknown option
        var badName = new Dictionary<string, OptionValue> { ["type"] = OptionValue.Text("mac") };
        var badKind = new Dictionary<string, OptionValue>
        {
            ["type"] = OptionValue.Integer(1),
            ["style"] = OptionValue.Text("unix")
        };

        // Act: create the rule from both
        var first = NewLinesRule.Descriptor.Create(badName);
        var second = NewLinesRule.Descriptor.Create(badKind);

        // Assert: no rule; the first names the allowed values; the second reports both options
        Assert.Null(first.Rule);
        var problem = Assert.Single(first.Problems);
        Assert.Equal("type", problem.OptionName);
        Assert.Contains("unix, dos, platform", problem.Message);
        Assert.Null(second.Rule);
        Assert.Equal(["style", "type"], second.Problems.Select(p => p.OptionName));
    }

    /// <summary>
    ///     Validates the identifier, that case matters for the type, and that a null document is rejected.
    /// </summary>
    [Fact]
    public void NewLinesRule_Create_IdentifierCaseAndNullDocument_AreChecked()
    {
        // Arrange: the rule with the default type, and a type with different casing
        var rule = CreateRule(null);
        var upper = NewLinesRule.Descriptor.Create(new Dictionary<string, OptionValue> { ["type"] = OptionValue.Text("UNIX") });

        // Act and assert: the identifier, the rejected casing, and the null check
        Assert.Equal("new-lines", rule.Id);
        Assert.Equal("new-lines", NewLinesRule.Descriptor.Id);
        Assert.Null(upper.Rule);
        Assert.Throws<ArgumentNullException>(() => rule.Check(null!));
    }
}
