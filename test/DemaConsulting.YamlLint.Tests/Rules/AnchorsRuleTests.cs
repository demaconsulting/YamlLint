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
///     Unit tests for <see cref="AnchorsRule"/>, <see cref="AnchorMap"/>, <see cref="AnchorDeclaration"/>, and
///     <see cref="AliasReference"/>.
/// </summary>
/// <remarks>
///     The expected findings are the output of yamllint 1.38 for the same texts. Directive comments are applied by
///     the linting engine, not by the rule; the engine tests cover them.
/// </remarks>
public class AnchorsRuleTests
{
    /// <summary>
    ///     The message prefix for an alias without a declared anchor.
    /// </summary>
    private const string Undeclared = "found undeclared alias";

    /// <summary>
    ///     The message prefix for an anchor that repeats a name.
    /// </summary>
    private const string Duplicated = "found duplicated anchor";

    /// <summary>
    ///     The message prefix for an anchor that no alias uses.
    /// </summary>
    private const string Unused = "found unused anchor";

    /// <summary>
    ///     Creates the rule from the given options.
    /// </summary>
    /// <param name="options">The options as pairs of name and value.</param>
    /// <returns>The creation result.</returns>
    private static RuleCreation Create(params (string Name, OptionValue Value)[] options) =>
        AnchorsRule.Descriptor.Create(options.ToDictionary(o => o.Name, o => o.Value));

    /// <summary>
    ///     Checks a text with a rule created with the given options.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="undeclared">The value of <c>forbid-undeclared-aliases</c>, or <see langword="null"/> for the default.</param>
    /// <param name="duplicated">The value of <c>forbid-duplicated-anchors</c>, or <see langword="null"/> for the default.</param>
    /// <param name="unused">The value of <c>forbid-unused-anchors</c>, or <see langword="null"/> for the default.</param>
    /// <returns>The findings.</returns>
    private static List<RuleFinding> Check(string text, bool? undeclared = null, bool? duplicated = null, bool? unused = null)
    {
        var options = new List<(string, OptionValue)>();
        if (undeclared is not null)
        {
            options.Add(("forbid-undeclared-aliases", OptionValue.Boolean(undeclared.Value)));
        }

        if (duplicated is not null)
        {
            options.Add(("forbid-duplicated-anchors", OptionValue.Boolean(duplicated.Value)));
        }

        if (unused is not null)
        {
            options.Add(("forbid-unused-anchors", OptionValue.Boolean(unused.Value)));
        }

        var rule = Create([.. options]).Rule!;
        return [.. rule.Check(SourceDocument.Create(text))];
    }

    /// <summary>
    ///     Builds a finding.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="column">The column.</param>
    /// <param name="prefix">The message prefix.</param>
    /// <param name="name">The name of the anchor or alias.</param>
    /// <returns>The finding.</returns>
    private static RuleFinding Finding(int line, int column, string prefix, string name) =>
        new(line, column, $"{prefix} \"{name}\"");

    /// <summary>
    ///     Validates that, by default, an alias of an anchor that is not declared before it is reported at the asterisk.
    /// </summary>
    [Theory]
    [InlineData("- *b\n", 1, 3, "b")]
    [InlineData("- *a\n- &a 1\n", 1, 3, "a")]
    [InlineData("- &a 1\n---\n- *a\n", 3, 3, "a")]
    [InlineData("- &a 1\n...\n---\n- *a\n", 4, 3, "a")]
    [InlineData("- &a 1\n- *A\n", 2, 3, "A")]
    [InlineData("<<: *u\n", 1, 5, "u")]
    [InlineData("- <<: *u\n  extra: 1\n", 1, 7, "u")]
    [InlineData("- \U0001F600\n- *u\n", 2, 3, "u")]
    [InlineData("%YAML 1.1\n--- &a 1\n...\n%YAML 1.1\n--- *a\n", 5, 5, "a")]
    public void AnchorsRule_Check_UndeclaredAlias_ReportsAtTheAlias(string text, int line, int column, string name)
    {
        // Arrange: a text with an alias that no anchor before it in its document declares

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: one finding at the asterisk
        Assert.Equal([Finding(line, column, Undeclared, name)], findings);
    }

    /// <summary>
    ///     Validates that every undeclared alias is reported, also when the name repeats.
    /// </summary>
    [Fact]
    public void AnchorsRule_Check_SeveralUndeclaredAliases_ReportsEach()
    {
        // Arrange: three aliases of two names that are not declared
        var text = Yaml.Lines("a: *x", "b: *y", "c: *x");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: all three, in document order
        Assert.Equal(
            [Finding(1, 4, Undeclared, "x"), Finding(2, 4, Undeclared, "y"), Finding(3, 4, Undeclared, "x")],
            findings);
    }

    /// <summary>
    ///     Validates that an alias of a declared anchor is not reported.
    /// </summary>
    [Theory]
    [InlineData("- &a 1\n- *a\n")]
    [InlineData("a: &x 1\nb: *x\nc: *x\n")]
    [InlineData("a: &x [*x]\n")]
    [InlineData("a: &x {k: *x}\n")]
    [InlineData("&x a: 1\nb: *x\n")]
    [InlineData("a: &x\n  - 1\nb: *x\n")]
    [InlineData("a: &x 1\nb: &x 2\nc: *x\n")]
    [InlineData("- &\u00E9 1\n")]
    [InlineData("# &a\n- 'x *a'\n- \"&b\"\n")]
    [InlineData("- \U0001F600 *u\n")]
    [InlineData("")]
    [InlineData("a: 1\n")]
    public void AnchorsRule_Check_DeclaredOrNoAlias_ReportsNothing(string text)
    {
        // Arrange: a text whose aliases are all declared, or that has no alias

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that the option set to false switches the check for undeclared aliases off.
    /// </summary>
    [Fact]
    public void AnchorsRule_Check_UndeclaredOptionFalse_ReportsNothing()
    {
        // Arrange: an undeclared alias and the option set to false
        var text = Yaml.Lines("- *a");

        // Act: check
        var findings = Check(text, undeclared: false);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that an anchor that repeats a name of its document is reported at the ampersand when the option
    ///     is on, and not by default.
    /// </summary>
    [Theory]
    [InlineData("- &a 1\n- &a 2\n", 2, 3, "a")]
    [InlineData("a: &x 1\nb: &y 2\nc: &x 3\nd: *x\n", 3, 4, "x")]
    public void AnchorsRule_Check_DuplicatedAnchor_ReportsAtTheRepeatOnlyWhenForbidden(string text, int line, int column, string name)
    {
        // Arrange: a text in which an anchor repeats a name

        // Act: check with the defaults and with the option on
        var byDefault = Check(text);
        var forbidden = Check(text, duplicated: true);

        // Assert: reported only with the option on
        Assert.Empty(byDefault);
        Assert.Equal([Finding(line, column, Duplicated, name)], forbidden);
    }

    /// <summary>
    ///     Validates that every repeat of a name is reported, not only the second.
    /// </summary>
    [Fact]
    public void AnchorsRule_Check_AnchorThreeTimes_ReportsEachRepeat()
    {
        // Arrange: one name declared three times
        var text = Yaml.Lines("- &a 1", "- &a 2", "- &a 3");

        // Act: check with the option on
        var findings = Check(text, duplicated: true);

        // Assert: the second and the third are reported
        Assert.Equal([Finding(2, 3, Duplicated, "a"), Finding(3, 3, Duplicated, "a")], findings);
    }

    /// <summary>
    ///     Validates that the same name in different documents is not a repeat.
    /// </summary>
    [Fact]
    public void AnchorsRule_Check_SameNameInNextDocument_IsNotDuplicated()
    {
        // Arrange: two documents that declare the same name
        var text = Yaml.Lines("- &a 1", "---", "- &a 2");

        // Act: check with the option on
        var findings = Check(text, duplicated: true);

        // Assert: nothing is reported for duplicates
        Assert.DoesNotContain(findings, f => f.Message.StartsWith(Duplicated, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that an anchor that no alias uses is reported at the ampersand when the option is on, and not
    ///     by default.
    /// </summary>
    [Theory]
    [InlineData("- &a 1\n", 1, 3, "a")]
    [InlineData("- &a 1\n- &b 2\n- *a\n", 2, 3, "b")]
    [InlineData("- &a 1\n- *a\n- &a 2\n", 3, 3, "a")]
    [InlineData("- &a 1\n- &a 2\n", 2, 3, "a")]
    [InlineData("- &a 1\n- [\n", 1, 3, "a")]
    public void AnchorsRule_Check_UnusedAnchor_ReportsAtTheAnchorOnlyWhenForbidden(string text, int line, int column, string name)
    {
        // Arrange: a text with an anchor that no alias uses

        // Act: check with the defaults and with the option on
        var byDefault = Check(text);
        var forbidden = Check(text, unused: true);

        // Assert: reported only with the option on
        Assert.Empty(byDefault);
        Assert.Equal([Finding(line, column, Unused, name)], forbidden);
    }

    /// <summary>
    ///     Validates that the anchors of every document are checked at the end of that document.
    /// </summary>
    [Theory]
    [InlineData("- &a 1\n---\n- &b 2\n")]
    [InlineData("- &a 1\n...\n---\n- &b 2\n")]
    public void AnchorsRule_Check_UnusedAnchorInEachDocument_ReportsEach(string text)
    {
        // Arrange: two documents, each with an anchor that nobody uses

        // Act: check with the option on
        var findings = Check(text, unused: true);

        // Assert: both anchors are reported at their own lines
        Assert.Equal(
            ["a", "b"],
            findings.Select(f => f.Message.Split('"')[1]));
    }

    /// <summary>
    ///     Validates that anchors that are used, or whose name is used after a repeat, are not reported as unused.
    /// </summary>
    [Theory]
    [InlineData("- &a 1\n- *a\n")]
    [InlineData("a: &x 1\nb: &x 2\nc: *x\n")]
    [InlineData("a: &x [*x]\n")]
    public void AnchorsRule_Check_UsedAnchor_ReportsNothingWhenUnusedForbidden(string text)
    {
        // Arrange: a text whose anchors are used

        // Act: check with the option on
        var findings = Check(text, unused: true);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that an anchor of a document that the scanner failed in is not reported as unused.
    /// </summary>
    [Fact]
    public void AnchorsRule_Check_UnusedAnchorBeforeScannerFailure_IsNotReported()
    {
        // Arrange: an anchor and then an unterminated quoted scalar, which stops the scanner before the end
        const string text = "- &a 1\n- 'x\n";

        // Act: check with the option on
        var findings = Check(text, unused: true);

        // Assert: the end of the document was not reached, so nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that a repeated anchor that is also unused is reported twice, in the order of the messages.
    /// </summary>
    [Fact]
    public void AnchorsRule_Check_RepeatedAndUnusedAnchor_ReportsBothAtTheSamePlace()
    {
        // Arrange: two anchors of one name, none used, and an alias of an undeclared name
        var text = Yaml.Lines("- &a 1", "- &a 2", "- *u", "- &z 3");

        // Act: check with all options on
        var findings = Check(text, undeclared: true, duplicated: true, unused: true);

        // Assert: the repeat is reported as duplicated and as unused, and the other findings follow in order
        Assert.Equal(
            [
                Finding(2, 3, Duplicated, "a"),
                Finding(2, 3, Unused, "a"),
                Finding(3, 3, Undeclared, "u"),
                Finding(4, 3, Unused, "z")
            ],
            findings);
    }

    /// <summary>
    ///     Validates that the three checks are independent of each other.
    /// </summary>
    [Fact]
    public void AnchorsRule_Check_UndeclaredOffOthersOn_ReportsOnlyThoseOthers()
    {
        // Arrange: a repeated anchor, an alias of an undeclared name
        var text = Yaml.Lines("- &a 1", "- &a 2", "- *u");

        // Act: check with the undeclared check off and the others on
        var findings = Check(text, undeclared: false, duplicated: true, unused: true);

        // Assert: no finding for the alias
        Assert.Equal([Finding(2, 3, Duplicated, "a"), Finding(2, 3, Unused, "a")], findings);
    }

    /// <summary>
    ///     Validates that carriage return line feed endings give the same findings as line feed endings.
    /// </summary>
    [Fact]
    public void AnchorsRule_Check_CrlfAndLf_GiveSameFindings()
    {
        // Arrange: the same document with both line endings
        var lf = Yaml.Lines("- &a 1", "- *b");
        var crlf = Yaml.LinesCrlf("- &a 1", "- *b");

        // Act: check both
        var lfFindings = Check(lf, unused: true);
        var crlfFindings = Check(crlf, unused: true);

        // Assert: the findings are equal
        Assert.Equal([Finding(1, 3, Unused, "a"), Finding(2, 3, Undeclared, "b")], lfFindings);
        Assert.Equal(lfFindings, crlfFindings);
    }

    /// <summary>
    ///     Validates that a text without a final line break is checked like one with it.
    /// </summary>
    [Fact]
    public void AnchorsRule_Check_NoFinalLineBreak_ReportsLikeWithOne()
    {
        // Arrange: a document that ends without a line break
        var text = Yaml.LinesWithoutFinalNewline("- &a 1", "- *b");

        // Act: check
        var findings = Check(text);

        // Assert: the alias is reported
        Assert.Equal([Finding(2, 3, Undeclared, "b")], findings);
    }

    /// <summary>
    ///     Validates that the column counts code points, so that an astral character does not shift a finding.
    /// </summary>
    [Fact]
    public void AnchorsRule_Check_AstralCharacterBeforeAlias_ReportsCodePointColumn()
    {
        // Arrange: a flow sequence with an astral character before the alias
        const string text = "[\U0001F600, *u]\n";

        // Act: check
        var findings = Check(text);

        // Assert: the column of the alias counts the character as one
        Assert.Equal([Finding(1, 5, Undeclared, "u")], findings);
    }

    /// <summary>
    ///     Validates that an alias before a syntax error is checked, and that a syntax error after the anchors does not
    ///     stop the rule from reporting the unused ones when the scanner read the whole text.
    /// </summary>
    [Fact]
    public void AnchorsRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError()
    {
        // Arrange: an undeclared alias, and then an unterminated quoted scalar
        const string text = "- *u\n- x\n- 'y\n";

        // Act: check
        var findings = Check(text);

        // Assert: the alias before the error is reported
        Assert.Equal([Finding(1, 3, Undeclared, "u")], findings);
    }

    /// <summary>
    ///     Validates that a failure before any token was settled leaves nothing to check and does not throw.
    /// </summary>
    [Fact]
    public void AnchorsRule_Check_FailureBeforeContent_ReportsNothing()
    {
        // Arrange: a text that the scanner rejects at the first character
        const string text = "'";

        // Act: check with all options on
        var findings = Check(text, true, true, true);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that the declarations and aliases that a fixer needs are read with their token indexes, the
    ///     scope, the repeat flag, the number of uses, and the declaration that each alias refers to.
    /// </summary>
    [Fact]
    public void AnchorMap_Read_AnchorsAndAliases_ReturnsDeclarationsAndReferences()
    {
        // Arrange: a name declared twice with an alias between, an alias of an unknown name, and a second document
        var stream = SourceDocument.Create(Yaml.Lines("- &a 1", "- *a", "- &a 2", "- *u", "---", "- &b 3")).Tokens;

        // Act: read the map
        var map = AnchorMap.Read(stream);

        // Assert: three declarations and two aliases
        Assert.Multiple(
            () => Assert.Equal(["a", "a", "b"], map.Anchors.Select(a => a.Name)),
            () => Assert.Equal([0, 0, 1], map.Anchors.Select(a => a.Scope)),
            () => Assert.Equal([false, true, false], map.Anchors.Select(a => a.RepeatsEarlier)),
            () => Assert.Equal([1, 0, 0], map.Anchors.Select(a => a.UseCount)),
            () => Assert.Equal([false, true, true], map.Anchors.Select(a => a.IsLastOfScope)),
            () => Assert.All(map.Anchors, a => Assert.Equal(TokenKind.Anchor, stream.Tokens[a.TokenIndex].Kind)),
            () => Assert.Equal(["a", "u"], map.Aliases.Select(a => a.Name)),
            () => Assert.Equal([0, -1], map.Aliases.Select(a => a.DeclarationIndex)),
            () => Assert.All(map.Aliases, a => Assert.Equal(TokenKind.Alias, stream.Tokens[a.TokenIndex].Kind)));
    }

    /// <summary>
    ///     Validates that the anchors of a scope that the scanner did not finish are not marked as last of the scope.
    /// </summary>
    [Fact]
    public void AnchorMap_Read_ScannerFailure_LastScopeIsNotComplete()
    {
        // Arrange: a first document that ended, and a second document whose scanner failed
        var stream = SourceDocument.Create("- &a 1\n---\n- &b 2\n- 'x\n").Tokens;

        // Act: read the map
        var map = AnchorMap.Read(stream);

        // Assert: only the anchor of the document that ended is last of its scope
        Assert.Equal([true, false], map.Anchors.Select(a => a.IsLastOfScope));
    }

    /// <summary>
    ///     Validates that the reader rejects a null token view.
    /// </summary>
    [Fact]
    public void AnchorMap_Read_NullStream_ThrowsArgumentNullException()
    {
        // Arrange: no setup required

        // Act and assert: a null token view is rejected
        Assert.Throws<ArgumentNullException>(() => AnchorMap.Read(null!));
    }

    /// <summary>
    ///     Validates that the rule has its identifier and is created from no options.
    /// </summary>
    [Fact]
    public void AnchorsRule_Create_NoOptions_CreatesRuleWithId()
    {
        // Arrange: no options

        // Act: create the rule
        var creation = Create();

        // Assert: a rule with the identifier and the descriptor name, and no problem
        Assert.Multiple(
            () => Assert.Empty(creation.Problems),
            () => Assert.Equal("anchors", creation.Rule!.Id),
            () => Assert.Equal("anchors", AnchorsRule.Descriptor.Id));
    }

    /// <summary>
    ///     Validates that an alias is reported by default and an anchor is not, with no option set.
    /// </summary>
    [Fact]
    public void AnchorsRule_Check_NoOptions_UsesDefaults()
    {
        // Arrange: an undeclared alias, a repeated anchor, and an unused anchor
        var text = Yaml.Lines("- &a 1", "- &a 2", "- *u");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: only the alias is reported
        Assert.Equal([Finding(3, 3, Undeclared, "u")], findings);
    }

    /// <summary>
    ///     Validates that a value of the wrong kind is reported with the option name and no rule is created.
    /// </summary>
    [Theory]
    [InlineData("forbid-undeclared-aliases")]
    [InlineData("forbid-duplicated-anchors")]
    [InlineData("forbid-unused-anchors")]
    public void AnchorsRule_Create_OptionOfWrongKind_ReportsOptionProblem(string name)
    {
        // Arrange: a text value for a boolean option

        // Act: create the rule
        var creation = Create((name, OptionValue.Text("true")));

        // Assert: no rule, and one problem that names the option
        Assert.Null(creation.Rule);
        var problem = Assert.Single(creation.Problems);
        Assert.Equal(name, problem.OptionName);
        Assert.Contains("must be true or false", problem.Message);
    }

    /// <summary>
    ///     Validates that an unknown option is reported together with an invalid one.
    /// </summary>
    [Fact]
    public void AnchorsRule_Create_UnknownAndInvalidOptions_AreReportedTogether()
    {
        // Arrange: an unknown option and an invalid known one
        // Act: create the rule
        var creation = Create(("other", OptionValue.Boolean(true)), ("forbid-unused-anchors", OptionValue.Integer(1)));

        // Assert: both are reported by name
        Assert.Null(creation.Rule);
        Assert.Equal(["forbid-unused-anchors", "other"], creation.Problems.Select(p => p.OptionName).Order(StringComparer.Ordinal));
    }

    /// <summary>
    ///     Validates that a null document is rejected when the rule is called, not when the findings are read.
    /// </summary>
    [Fact]
    public void AnchorsRule_Check_NullDocument_ThrowsArgumentNullException()
    {
        // Arrange: the rule
        var rule = Create().Rule!;

        // Act and assert: the call throws before the result is enumerated
        Assert.Throws<ArgumentNullException>(() => rule.Check(null!));
    }

    /// <summary>
    ///     Validates that a duplicated anchor is renamed, with the aliases that refer to it, to a name that nothing
    ///     in the text uses.
    /// </summary>
    [Theory]
    [InlineData("a: &x 1\nb: &x 2\nc: *x\n", "a: &x 1\nb: &x_2 2\nc: *x_2\n")]
    [InlineData("a: &x 1\nb: *x\nc: &x 2\nd: *x\n", "a: &x 1\nb: *x\nc: &x_2 2\nd: *x_2\n")]
    [InlineData("a: &x 1\nb: &x 2\nc: &x 3\nd: *x\n", "a: &x 1\nb: &x_2 2\nc: &x_3 3\nd: *x_3\n")]
    [InlineData("a: &x 1\nb: &x 2\nc: &x_2 3\nd: *x_2\n", "a: &x 1\nb: &x_3 2\nc: &x_2 3\nd: *x_2\n")]
    [InlineData("a: &x 1\r\nb: &x 2\r\nc: *x\r\n", "a: &x 1\r\nb: &x_2 2\r\nc: *x_2\r\n")]
    [InlineData("a: &x 1\n---\nb: &x 2\nc: *x\n", "a: &x 1\n---\nb: &x 2\nc: *x\n")]
    [InlineData("a: &x [1]\nb: &x [2]\nc: [*x, *x]\n", "a: &x [1]\nb: &x_2 [2]\nc: [*x_2, *x_2]\n")]
    [InlineData("a: &x 1\nb: &x 2", "a: &x 1\nb: &x_2 2")]
    [InlineData("a: &x [1\nb: &x 2\n", "a: &x [1\nb: &x 2\n")]
    [InlineData("a: &x yes\nb: &x 0o10\nc: *x\nd: [*x]\n", "a: &x yes\nb: &x_2 0o10\nc: *x_2\nd: [*x_2]\n")]
    [InlineData("", "")]
    public void AnchorsRule_Fix_DuplicatedAnchors_AreRenamedWithTheirAliases(string text, string expected)
    {
        // Arrange: anchors that are declared more than once, with aliases between and after the declarations

        // Act: fix with the check of duplicated anchors on and unused anchors off
        var fixedFile = FixSupport.FixOnly(text, "anchors", RuleFixing.Bool("forbid-duplicated-anchors", true));

        // Assert: the later declarations are renamed, and the data is the same
        Assert.Equal(expected, fixedFile.FixedText);
        Assert.Empty(fixedFile.RefusedFixes);
    }

    /// <summary>
    ///     Validates that an unused anchor is removed with the blanks that belong to it, and a line that has
    ///     nothing else disappears.
    /// </summary>
    [Theory]
    [InlineData("a: &x 1\nb: 2\n", "a: 1\nb: 2\n")]
    [InlineData("a: &x # c\n  b: 1\n", "a: # c\n  b: 1\n")]
    [InlineData("a: &x\n  b: 1\n", "a:\n  b: 1\n")]
    [InlineData("a: &x   \n  b: 1\n", "a:\n  b: 1\n")]
    [InlineData("- &x a\n", "- a\n")]
    [InlineData("&x\na: 1\n", "a: 1\n")]
    [InlineData("a:\n  &x\n  b: 1\n", "a:\n  b: 1\n")]
    [InlineData("&x a: 1\n", "a: 1\n")]
    [InlineData("a: !!str &x v\n", "a: !!str v\n")]
    [InlineData("a: &x [1, 2]\n", "a: [1, 2]\n")]
    [InlineData("a: &x 1\r\nb: &y 2\r\n", "a: 1\r\nb: 2\r\n")]
    [InlineData("a: &x 1\n---\nb: &x 2\n", "a: 1\n---\nb: 2\n")]
    [InlineData("a: &x 1", "a: 1")]
    [InlineData("a: &x 1\nb: *x\n", "a: &x 1\nb: *x\n")]
    [InlineData("a: &x [1\n", "a: &x [1\n")]
    public void AnchorsRule_Fix_UnusedAnchors_AreRemoved(string text, string expected)
    {
        // Arrange: anchors that no alias uses, in several positions

        // Act: fix with the check of unused anchors on
        var fixedFile = FixSupport.FixOnly(text, "anchors", RuleFixing.Bool("forbid-unused-anchors", true));

        // Assert: the unused anchors are gone, and the data is the same
        Assert.Equal(expected, fixedFile.FixedText);
        Assert.Empty(fixedFile.RefusedFixes);
    }

    /// <summary>
    ///     Validates that the problems that have no fix stay: an undeclared alias, an anchor with a name that
    ///     loaders read differently, and an unused anchor on a key without text.
    /// </summary>
    [Theory]
    [InlineData("a: *x\n", "forbid-undeclared-aliases")]
    [InlineData("a: &é 1\n", "forbid-unused-anchors")]
    [InlineData("a: &a:b 1\n", "forbid-unused-anchors")]
    [InlineData("a: &é 1\nb: &é 2\n", "forbid-duplicated-anchors")]
    [InlineData("&x : a\n", "forbid-unused-anchors")]
    public void AnchorsRule_Fix_ProblemWithoutFix_StaysReported(string text, string option)
    {
        // Arrange: a problem that the rule cannot fix

        // Act: fix with the one option on
        var fixedFile = FixSupport.FixOnly(text, "anchors", RuleFixing.Bool(option, true));

        // Assert: the text is unchanged and a problem that is not fixable remains
        Assert.Equal(text, fixedFile.FixedText);
        Assert.NotEmpty(fixedFile.RemainingProblems);
        Assert.All(fixedFile.RemainingProblems, problem => Assert.False(problem.Fixable));
    }

    /// <summary>
    ///     Validates that the fix of an unused anchor that is also a duplicate renames before it removes, in
    ///     separate passes, and ends clean.
    /// </summary>
    [Fact]
    public void AnchorsRule_Fix_DuplicatedAndUnusedAnchors_EndsWithoutAnchorProblems()
    {
        // Arrange: two declarations of one name and no alias
        const string text = "a: &x 1\nb: &x 2\n";

        // Act: fix with both checks on
        var fixedFile = FixSupport.FixOnly(
            text,
            "anchors",
            RuleFixing.Bool("forbid-duplicated-anchors", true),
            RuleFixing.Bool("forbid-unused-anchors", true));

        // Assert: the result has no anchor and no problem
        Assert.Equal("a: 1\nb: 2\n", fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
    }

    /// <summary>
    ///     Validates the contract of the rule as a fixable rule: partially fixable, in the content phase, without a
    ///     relaxation of the data.
    /// </summary>
    [Fact]
    public void AnchorsRule_Analyze_Contract_PartialFixabilityContentPhaseAndNoRelaxation()
    {
        // Arrange: the rule created with the defaults
        var rule = RuleFixing.Create(AnchorsRule.Descriptor);

        // Act and assert: the catalog and the rule agree, and the arguments are validated
        Assert.Equal(RuleFixability.Partial, RuleCatalog.GetFixability("anchors"));
        Assert.Equal(FixPhase.Content, rule.Phase);
        Assert.Equal(DataRelaxation.None, rule.Relaxation);
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => rule.Analyze(null!, FixContext.Default)).ParamName);
        Assert.Equal("context", Assert.Throws<ArgumentNullException>(() => rule.Analyze(SourceDocument.Create("a: 1\n"), null!)).ParamName);
    }

    /// <summary>
    ///     Validates the edits of a rename: the anchor first, then its aliases in text order.
    /// </summary>
    [Fact]
    public void AnchorsRule_Analyze_DuplicatedAnchor_RenamesTheAnchorAndItsAliases()
    {
        // Arrange: one duplicate with one alias
        const string text = "a: &x 1\nb: &x 2\nc: *x\n";

        // Act: analyze with the check of duplicated anchors on
        var fix = Assert.Single(RuleFixing.Analyze(AnchorsRule.Descriptor, text, RuleFixing.Bool("forbid-duplicated-anchors", true)));

        // Assert: the anchor and the alias are replaced
        Assert.Equal([TextEdit.Replace(11, 13, "&x_2"), TextEdit.Replace(19, 21, "*x_2")], fix.Edits);
    }

    /// <summary>
    ///     Validates that the fix of an unused anchor decides on the checked tokens only when the scanner fails
    ///     after it: an anchor on a key without text is still reported as not fixable, and an anchor on a key
    ///     with text is still removed.
    /// </summary>
    [Theory]
    [InlineData("&x : 1\n---\nb: 2\n---\n'y\n", false)]
    [InlineData("a: &x 1\n---\nb: 2\n---\n'y\n", true)]
    public void AnchorsRule_Analyze_UnusedAnchorBeforeScannerFailure_DecidesOnTheCheckedTokens(string text, bool fixable)
    {
        // Arrange: an unused anchor in a complete document, then another document, followed by an unterminated quoted scalar

        // Act: analyze with the check of unused anchors on
        var fix = Assert.Single(RuleFixing.Analyze(AnchorsRule.Descriptor, text, RuleFixing.Bool("forbid-unused-anchors", true)));

        // Assert: the fix is offered only for the anchor that is not on an empty key
        Assert.Equal(fixable, fix.IsFixable);
    }
}
