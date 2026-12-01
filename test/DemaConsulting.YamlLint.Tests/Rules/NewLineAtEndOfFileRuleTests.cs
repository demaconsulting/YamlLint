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
///     Unit tests for <see cref="NewLineAtEndOfFileRule"/>.
/// </summary>
public class NewLineAtEndOfFileRuleTests
{
    /// <summary>
    ///     The message that the rule reports.
    /// </summary>
    private const string Message = "no new line character at the end of file";

    /// <summary>
    ///     Creates the rule with no options.
    /// </summary>
    /// <returns>The rule.</returns>
    private static ILintRule CreateRule() =>
        NewLineAtEndOfFileRule.Descriptor.Create(new Dictionary<string, OptionValue>()).Rule!;

    /// <summary>
    ///     Checks a text with the rule.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <returns>The findings.</returns>
    private static List<RuleFinding> Check(string text) => [.. CreateRule().Check(SourceDocument.Create(text))];

    /// <summary>
    ///     Validates that a document that ends with a line feed has no findings.
    /// </summary>
    [Fact]
    public void NewLineAtEndOfFileRule_Check_EndsWithLineFeed_ReportsNothing()
    {
        // Arrange: lines that all end with a line feed
        var text = Yaml.Lines("a: 1", "b: 2");

        // Act: check the document
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that a document that ends with a carriage return and a line feed has no findings.
    /// </summary>
    [Fact]
    public void NewLineAtEndOfFileRule_Check_EndsWithCrlf_ReportsNothing()
    {
        // Arrange: lines that all end with carriage return and line feed
        var text = Yaml.LinesCrlf("a: 1", "b: 2");

        // Act: check the document
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that a missing final line feed is reported on the last line after its last character.
    /// </summary>
    [Fact]
    public void NewLineAtEndOfFileRule_Check_MissingFinalNewline_ReportsLastLineAfterLastCharacter()
    {
        // Arrange: three lines, the last one without a terminator
        var text = Yaml.LinesWithoutFinalNewline("a: 1", "b: 2", "c: 3");

        // Act: check the document
        var findings = Check(text);

        // Assert: one finding on line 3 at column 5, just after "c: 3"
        Assert.Equal([new RuleFinding(3, 5, Message)], findings);
    }

    /// <summary>
    ///     Validates that the empty text has no findings.
    /// </summary>
    [Fact]
    public void NewLineAtEndOfFileRule_Check_EmptyText_ReportsNothing()
    {
        // Arrange: the empty text

        // Act: check the document
        var findings = Check(string.Empty);

        // Assert: an empty file needs no final line feed
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that a last line of only spaces without a terminator is still reported.
    /// </summary>
    [Fact]
    public void NewLineAtEndOfFileRule_Check_WhitespaceOnlyLastLine_IsReported()
    {
        // Arrange: a first line and a last line of three spaces without a terminator
        var text = Yaml.LinesWithoutFinalNewline("a: 1", Yaml.Spaces(3));

        // Act: check the document
        var findings = Check(text);

        // Assert: reported at the column after the spaces
        Assert.Equal([new RuleFinding(2, 4, Message)], findings);
    }

    /// <summary>
    ///     Validates that a text that is a single line without a terminator is reported.
    /// </summary>
    [Fact]
    public void NewLineAtEndOfFileRule_Check_SingleLineWithoutTerminator_IsReported()
    {
        // Arrange: one line with no terminator
        const string text = "a";

        // Act: check the document
        var findings = Check(text);

        // Assert: reported on line 1 after the character
        Assert.Equal([new RuleFinding(1, 2, Message)], findings);
    }

    /// <summary>
    ///     Validates that a final carriage return alone is not a terminator, and that the column counts code
    ///     points.
    /// </summary>
    [Fact]
    public void NewLineAtEndOfFileRule_Check_LoneCarriageReturnAndAstralCharacter_ColumnCountsCodePoints()
    {
        // Arrange: a last line with an astral character and a carriage return but no line feed
        var text = "a: " + char.ConvertFromUtf32(0x1F600) + "\r";

        // Act: check the document
        var findings = Check(text);

        // Assert: four code points ("a", ":", " ", and the astral character) plus the carriage return, so column 6
        Assert.Equal([new RuleFinding(1, 6, Message)], findings);
    }

    /// <summary>
    ///     Validates that the rule has its identifier, accepts no options, and rejects a null document.
    /// </summary>
    [Fact]
    public void NewLineAtEndOfFileRule_Create_Options_AcceptsNoneAndRejectsAny()
    {
        // Arrange: no options, and an option that the rule does not have
        var none = new Dictionary<string, OptionValue>();
        var unknown = new Dictionary<string, OptionValue> { ["type"] = OptionValue.Text("unix") };

        // Act: create the rule both ways
        var created = NewLineAtEndOfFileRule.Descriptor.Create(none);
        var rejected = NewLineAtEndOfFileRule.Descriptor.Create(unknown);

        // Assert: the first creates the rule, the second reports the option
        Assert.Equal("new-line-at-end-of-file", created.Rule?.Id);
        Assert.Null(rejected.Rule);
        Assert.Equal("type", Assert.Single(rejected.Problems).OptionName);
        Assert.Throws<ArgumentNullException>(() => created.Rule!.Check(null!));
    }
}
