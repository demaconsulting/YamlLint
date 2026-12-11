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

using System.Globalization;
using System.Text.RegularExpressions;
using DemaConsulting.HelpCards.Catalog;
using DemaConsulting.HelpCards.Integration;
using DemaConsulting.HelpCards.Testing;
using DemaConsulting.YamlLint.Rules;
using DemaConsulting.YamlLint.Tool.Cli;

namespace DemaConsulting.YamlLint.Tool.Tests.Cli;

/// <summary>
///     Unit tests for the HelpCommand class.
/// </summary>
public class HelpCommandTests
{
    /// <summary>
    ///     The widest line a printed help card may have.
    /// </summary>
    private const int MaxLineWidth = 120;

    /// <summary>
    ///     The terminal width at which the prose of every printed help card must fit.
    /// </summary>
    private const int TerminalWidth = 80;

    /// <summary>
    ///     The version the width test prints for the <c>{{version}}</c> token: a long prerelease version
    ///     with a commit hash, fixed so that the measured width does not depend on how the build stamps the
    ///     tool (a local build prints <c>0.0.0+hash</c>, a CI build <c>0.0.0-run.N+hash</c>).
    /// </summary>
    private const string RepresentativeVersion = "10.0.0-preview.123+0123456789abcdef0123456789abcdef01234567";

    /// <summary>
    ///     Test that the help verb alone prints the topic index and exits with code 0.
    /// </summary>
    [Fact]
    public void HelpCommand_TryRun_HelpVerb_PrintsTopicIndexAndReturnsZero()
    {
        // Arrange: a help command that writes to memory
        using var output = new StringWriter();
        using var error = new StringWriter();
        var command = HelpCommand.Create(output, error);

        // Act: run the help verb
        var answered = command.TryRun(["help"], out var exitCode);

        // Assert: the command answered, succeeded, and listed every root topic as an id and description row
        Assert.True(answered);
        Assert.Equal(0, exitCode);
        Assert.Contains($"Help topics ({HelpCommand.ToolName} help <topic>):", output.ToString());
        foreach (var topic in HelpCommand.RootCardIds)
        {
            Assert.Matches($@"(?m)^[ \t]*{topic}[ \t]{{2,}}\S", output.ToString());
        }
    }

    /// <summary>
    ///     Test that the shipped catalog passes validation with warnings treated as errors; the
    ///     validation covers the expected topics, the purpose tags, and the command examples.
    /// </summary>
    [Fact]
    public void HelpCommand_CreateOptions_ShippedCatalog_PassesValidation()
    {
        // Arrange: validate exactly the composition the tool ships, with warnings as errors
        var configuration = HelpCommand.CreateOptions().GetCatalogConfiguration();
        var options = new HelpValidationOptions { WarningsAreErrors = true };

        // Act: validate the catalog; the validator throws an exception that lists every defect
        var exception = Record.Exception(() => HelpCardValidator.AssertValid(configuration, options));

        // Assert: no defect was found
        Assert.Null(exception);
    }

    /// <summary>
    ///     Test that the root cards are the topics of the tool (the usage topics, the fixing topic, and one card
    ///     for each rule), and that the catalog shows exactly them.
    /// </summary>
    [Fact]
    public void HelpCommand_RootCardIds_ShippedCatalog_AreTheExpectedTopics()
    {
        // Arrange: the topics that the tool must offer and the catalog it ships
        string[] expected =
        [
            "getting-started", "command-line", "configuration", "directives", "output-formats", "rules", "syntax",
            "self-validation", "fixing", "line-length", "trailing-spaces", "new-line-at-end-of-file", "new-lines",
            "empty-lines", "document-start", "document-end", "colons", "commas", "hyphens", "braces", "brackets",
            "comments", "comments-indentation", "indentation", "truthy", "octal-values", "float-values",
            "empty-values", "anchors", "key-duplicates", "key-ordering", "quoted-strings", "migration"
        ];
        var catalog = HelpCatalog.Create(HelpCommand.CreateOptions().GetCatalogConfiguration());

        // Act: read the root cards of the catalog
        var roots = catalog.Roots.Select(card => card.Id).ToList();

        // Assert: the constant, the catalog, and the expected set agree
        Assert.Equal(expected.Order(StringComparer.Ordinal), HelpCommand.RootCardIds.Order(StringComparer.Ordinal));
        Assert.Equal(expected.Order(StringComparer.Ordinal), roots.Order(StringComparer.Ordinal));
    }

    /// <summary>
    ///     Test that every rule the library checks, and the <c>syntax</c> problem, has a root card that is
    ///     tagged as a rule card; the library is the source of truth, so a rule without a card fails here.
    /// </summary>
    [Fact]
    public void HelpCommand_CreateOptions_EveryImplementedRule_HasRuleCard()
    {
        // Arrange: the catalog the tool ships and every id that a lint run can report
        var catalog = HelpCatalog.Create(HelpCommand.CreateOptions().GetCatalogConfiguration());
        var reportable = RuleCatalog.ImplementedRuleIds.Append("syntax").ToList();

        // Act: find the card of each id
        var cards = reportable.Select(id => (Id: id, Card: catalog.Find(id))).ToList();

        // Assert: each id has a root card with exactly that id and the tag "rule"
        Assert.All(cards, entry =>
        {
            Assert.NotNull(entry.Card);
            Assert.Equal(entry.Id, entry.Card.Id);
            Assert.Null(entry.Card.ParentId);
            Assert.Contains("rule", entry.Card.Tags);
        });
    }

    /// <summary>
    ///     Test that the help command resolves the id of every rule card, so that the command named in a report
    ///     prints the card.
    /// </summary>
    [Fact]
    public void HelpCommand_TryRun_RuleCardId_PrintsTheCard()
    {
        // Arrange: every id that a lint run can report
        var reportable = RuleCatalog.ImplementedRuleIds.Append("syntax").ToList();

        foreach (var id in reportable)
        {
            using var output = new StringWriter();
            using var error = new StringWriter();
            var command = HelpCommand.Create(output, error);

            // Act: run "help <rule id>"
            var answered = command.TryRun(["help", id], out var exitCode);

            // Assert: the card was printed and says how to fix the problem
            Assert.True(answered);
            Assert.Equal(0, exitCode);
            Assert.Contains("How to fix", output.ToString());
        }
    }

    /// <summary>
    ///     Test that listing the cards with the tag <c>rule</c> shows every rule card.
    /// </summary>
    [Fact]
    public void HelpCommand_TryRun_RuleTag_ListsRuleCards()
    {
        // Arrange: a help command that writes to memory
        using var output = new StringWriter();
        using var error = new StringWriter();
        var command = HelpCommand.Create(output, error);

        // Act: list the cards that have the tag rule
        var answered = command.TryRun(["help", "--tag", "rule"], out var exitCode);

        // Assert: every implemented rule and the syntax card are listed with their commands
        Assert.True(answered);
        Assert.Equal(0, exitCode);
        foreach (var id in RuleCatalog.ImplementedRuleIds.Append("syntax"))
        {
            Assert.Contains($"{HelpCommand.ToolName} help {id}", output.ToString());
        }
    }

    /// <summary>
    ///     Test that the rules card lists all 23 yamllint rules with the word that says whether <c>--fix</c> fixes
    ///     them, and says that all rules are checked only when the library implements every rule; the library is
    ///     the source of truth, so a rule whose status changes fails here until the card says so.
    /// </summary>
    [Fact]
    public void HelpCommand_CreateOptions_RulesCard_ListsEveryRuleWithItsStatus()
    {
        // Arrange: the body of the rules card
        var catalog = HelpCatalog.Create(HelpCommand.CreateOptions().GetCatalogConfiguration());
        var card = catalog.Find("rules");
        Assert.NotNull(card);
        var body = card.Body.ReplaceLineEndings("\n");
        var items = body.Split('\n').Where(line => line.StartsWith("- ", StringComparison.Ordinal)).ToList();

        // Act: find the list item of each rule, "- id: default LEVEL, relaxed LEVEL, fixable WORD."
        var found = RuleCatalog.RuleIds
            .Select(id => (Id: id, Item: items.SingleOrDefault(item => item.StartsWith($"- {id}: ", StringComparison.Ordinal))))
            .ToList();

        // Assert: every rule has one item with both preset levels and the fixable word of the library, and the
        // card claims that all rules are checked exactly when the library implements all of them
        Assert.Equal(23, found.Count);
        Assert.All(found, entry =>
        {
            Assert.NotNull(entry.Item);
            var match = Regex.Match(
                entry.Item,
                @"^- [a-z-]+: default (error|warning|disabled), relaxed (error|warning|disabled), fixable ([a-z]+)\.$");
            Assert.True(match.Success, $"The rules card item of '{entry.Id}' is not in the expected form: {entry.Item}");
            Assert.Equal(FixableWord(entry.Id), match.Groups[3].Value);
        });
        Assert.Equal(
            RuleCatalog.RuleIds.All(RuleCatalog.IsImplemented),
            string.Join(' ', body.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
                .Contains("All 23 rules report problems", StringComparison.Ordinal));
    }

    /// <summary>
    ///     Gets the word that the help cards use for the fixability of a rule.
    /// </summary>
    /// <param name="ruleId">The rule.</param>
    /// <returns><c>unsafe</c> for a rule that is fixed only with the unsafe fixes, else <c>yes</c> for full, <c>partial</c>, or <c>no</c>.</returns>
    private static string FixableWord(string ruleId) =>
        RuleCatalog.GetFixSafety(ruleId) == FixSafety.Unsafe
            ? "unsafe"
            : RuleCatalog.GetFixability(ruleId) switch
            {
                RuleFixability.Full => "yes",
                RuleFixability.Partial => "partial",
                _ => "no"
            };

    /// <summary>
    ///     Test that every rule card opens its "How to fix" section, after the "Reported as" section, with the line
    ///     that says whether <c>--fix</c> fixes the problem, with the value that the library reports for the rule;
    ///     the library is the source of truth, so a rule that gains or loses fixes fails here until its card says so.
    /// </summary>
    [Fact]
    public void HelpCommand_CreateOptions_EveryImplementedRule_CardStatesFixabilityOfTheLibrary()
    {
        // Arrange: the catalog the tool ships
        var catalog = HelpCatalog.Create(HelpCommand.CreateOptions().GetCatalogConfiguration());

        // Act: read the Fixable line of the card of each implemented rule
        var lines = RuleCatalog.ImplementedRuleIds
            .Select(id => (Id: id, Body: catalog.Find(id)!.Body.ReplaceLineEndings("\n")))
            .Select(card => (card.Id, card.Body, Start: card.Body.IndexOf("\nFixable: ", StringComparison.Ordinal) + 1))
            .ToList();

        // Assert: each card has the line once, as the first paragraph of the "How to fix" section that follows the
        // "Reported as" section, with the word of the library, and the paragraph mentions yamllint --fix
        Assert.All(lines, entry =>
        {
            var expected = $"Fixable: {FixableWord(entry.Id)}.";
            Assert.True(entry.Start > 0, $"Card '{entry.Id}' has no Fixable line.");
            Assert.StartsWith(expected, entry.Body[entry.Start..], StringComparison.Ordinal);
            Assert.Equal(entry.Start, entry.Body.LastIndexOf("\nFixable: ", StringComparison.Ordinal) + 1);

            var howToFix = entry.Body.IndexOf("## How to fix\n\nFixable: ", StringComparison.Ordinal);
            Assert.True(
                howToFix >= 0 && howToFix + "## How to fix\n\n".Length == entry.Start,
                $"The Fixable line of '{entry.Id}' does not open the How to fix section.");
            var reported = entry.Body.IndexOf("## Reported as\n", StringComparison.Ordinal);
            Assert.True(
                reported >= 0 && reported < howToFix,
                $"The How to fix section of '{entry.Id}' does not follow the Reported as section.");

            var end = entry.Body.IndexOf("\n\n", entry.Start, StringComparison.Ordinal);
            var fixParagraph = end < 0 ? entry.Body[entry.Start..] : entry.Body[entry.Start..end];
            Assert.Contains("yamllint --fix", fixParagraph.ReplaceLineEndings(" "), StringComparison.Ordinal);
        });
    }

    /// <summary>
    ///     Test that the command-line and fixing cards describe the unsafe-fixes option, and that the cards of the
    ///     rules that need it or never fix say so.
    /// </summary>
    [Fact]
    public void HelpCommand_CreateOptions_UnsafeFixes_AreExplainedByTheCards()
    {
        // Arrange: the catalog the tool ships, each card as one line of text
        var catalog = HelpCatalog.Create(HelpCommand.CreateOptions().GetCatalogConfiguration());
        string Text(string id) => string.Join(' ', catalog.Find(id)!.Body.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        // Act and assert: the option is listed and explained, the four rules point at it, key-duplicates never fixes
        Assert.Multiple(
            () => Assert.Contains("- --unsafe-fixes: With --fix, also run the unsafe fixes", Text("command-line"), StringComparison.Ordinal),
            () => Assert.Contains("never changes a value", Text("fixing"), StringComparison.Ordinal),
            () => Assert.Contains("only with --unsafe-fixes", Text("fixing"), StringComparison.Ordinal),
            () => Assert.All(
                new[] { "truthy", "octal-values", "float-values", "key-ordering" },
                id => Assert.Contains("yamllint --fix --unsafe-fixes", Text(id), StringComparison.Ordinal)),
            () => Assert.Contains("never changes a repeated key", Text("key-duplicates"), StringComparison.Ordinal));
    }

    /// <summary>
    ///     Test that the line-length card and the long-lines card say which long lines the fix never rewrites, that the
    ///     fix leaves them with a note, that a comment never moves off its line, and that the unsafe fixes fold quoted
    ///     text with line breaks.
    /// </summary>
    [Fact]
    public void HelpCommand_CreateOptions_LongLineCards_ExplainWhatTheFixLeaves()
    {
        // Arrange: the catalog the tool ships, each card as one line of text
        var catalog = HelpCatalog.Create(HelpCommand.CreateOptions().GetCatalogConfiguration());
        string Text(string id) => string.Join(' ', catalog.Find(id)!.Body.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        // Act and assert: the rule card and the child card of fixing state the behavior
        Assert.Multiple(
            () => Assert.Contains("It never rewrites a literal block (`|`), a key, or a long word", Text("line-length"), StringComparison.Ordinal),
            () => Assert.Contains("`not fixed` note", Text("line-length"), StringComparison.Ordinal),
            () => Assert.Contains("never moves a comment that stands behind a value", Text("line-length"), StringComparison.Ordinal),
            () => Assert.Contains("never moves a comment off its line", Text("fixing/long-lines"), StringComparison.Ordinal),
            () => Assert.Contains("not fixed (line-length): REASON", Text("fixing/long-lines"), StringComparison.Ordinal),
            () => Assert.Contains("With --unsafe-fixes, a quoted value with line breaks", Text("fixing/long-lines"), StringComparison.Ordinal),
            () => Assert.Contains("folds quoted text with line breaks", Text("fixing"), StringComparison.Ordinal));
    }

    /// <summary>
    ///     Test that the card of the <c>syntax</c> problem says that a syntax error is never fixed.
    /// </summary>
    [Fact]
    public void HelpCommand_CreateOptions_SyntaxCard_StatesThatSyntaxErrorsAreNeverFixed()
    {
        // Arrange: the card as one line of text
        var catalog = HelpCatalog.Create(HelpCommand.CreateOptions().GetCatalogConfiguration());
        var text = string.Join(' ', catalog.Find("syntax")!.Body.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        // Assert: the card says no, and that the file is not changed
        Assert.Contains("Fixable: no.", text, StringComparison.Ordinal);
        Assert.Contains("Syntax errors are never fixed", text, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that the fixing card is a root card with the tags and the aliases that lead to it, and that the
    ///     help search finds it.
    /// </summary>
    [Fact]
    public void HelpCommand_TryRun_FixingCard_IsRootCardFoundByAliasesAndSearch()
    {
        // Arrange: the shipped catalog
        var catalog = HelpCatalog.Create(HelpCommand.CreateOptions().GetCatalogConfiguration());
        var card = catalog.Find("fixing");

        // Assert: a root card for tutorials and reference, with the aliases a user may try
        Assert.NotNull(card);
        Assert.Null(card.ParentId);
        Assert.Contains("tutorial", card.Tags);
        Assert.Contains("reference", card.Tags);
        Assert.Contains("fix", card.Aliases);
        Assert.Contains("autofix", card.Aliases);

        // Act: ask for the card by its aliases, and search for it
        foreach (var name in new[] { "fix", "autofix" })
        {
            using var output = new StringWriter();
            using var error = new StringWriter();
            var answered = HelpCommand.Create(output, error).TryRun(["help", name], out var exitCode);

            // Assert: the card was printed
            Assert.True(answered);
            Assert.Equal(0, exitCode);
            Assert.StartsWith($"# {card.Title}", output.ToString());
        }

        using var searchOutput = new StringWriter();
        using var searchError = new StringWriter();
        var searched = HelpCommand.Create(searchOutput, searchError).TryRun(["help", "--search", "fix"], out var searchExitCode);
        Assert.True(searched);
        Assert.Equal(0, searchExitCode);
        Assert.Contains($"Help cards matching 'fix' ({HelpCommand.ToolName} help <topic>):", searchOutput.ToString());
        Assert.Matches(@"(?m)^[ \t]*fixing[ \t]{2,}\S", searchOutput.ToString());
    }

    /// <summary>
    ///     Test that a search for the words of a migrating user, <c>gitignore</c>, and <c>windows</c> finds the
    ///     card that answers them.
    /// </summary>
    /// <param name="words">The words searched for.</param>
    /// <param name="cardId">The id of the card that the search must list.</param>
    [Theory]
    [InlineData("gitignore", "configuration")]
    [InlineData("windows", "new-lines")]
    [InlineData("migration", "migration")]
    [InlineData("yamlfix", "migration")]
    [InlineData("python", "migration")]
    public void HelpCommand_TryRun_SearchForMigrationWords_FindsTheCard(string words, string cardId)
    {
        // Arrange: a help command that writes to memory
        using var output = new StringWriter();
        using var error = new StringWriter();
        var command = HelpCommand.Create(output, error);

        // Act: search for the words
        var answered = command.TryRun(["help", "--search", words], out var exitCode);

        // Assert: the card is listed
        Assert.True(answered);
        Assert.Equal(0, exitCode);
        Assert.Contains($"Help cards matching '{words}' ({HelpCommand.ToolName} help <topic>):", output.ToString());
        Assert.Matches($@"(?m)^[ \t]*{cardId}[ \t]{{2,}}\S", output.ToString());
    }

    /// <summary>
    ///     Test that the fixing and new-lines cards agree about line endings: a fix keeps them, except that the
    ///     fix of the new-lines rule converts them to the configured type.
    /// </summary>
    [Fact]
    public void HelpCommand_TryRun_FixingAndNewLinesCards_AgreeAboutLineEndings()
    {
        // Arrange and act: print the two cards
        string Print(string topic)
        {
            using var output = new StringWriter();
            using var error = new StringWriter();
            Assert.True(HelpCommand.Create(output, error).TryRun(["help", topic], out var exitCode));
            Assert.Equal(0, exitCode);
            return string.Join(" ", output.ToString().Split(default(char[]), StringSplitOptions.RemoveEmptyEntries));
        }

        var fixing = Print("fixing");
        var newLines = Print("new-lines");

        // Assert: each card states the exception, and neither claims that line endings are always kept
        Assert.Contains("except that the fix of `new-lines` converts them to its type", fixing, StringComparison.Ordinal);
        Assert.Contains("converts a file with Windows line endings (CRLF) to LF", newLines, StringComparison.Ordinal);
        Assert.Contains("Apart from this rule, a fix keeps the line endings", newLines, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that the fixing card has child cards for the fixable rules, the long lines, and the JSON fields, and
    ///     that the help command prints each of them.
    /// </summary>
    /// <param name="child">The id of the child card.</param>
    [Theory]
    [InlineData("fixing/rules")]
    [InlineData("fixing/long-lines")]
    [InlineData("fixing/json")]
    public void HelpCommand_TryRun_FixingChildCard_IsPrintedAndBelongsToFixing(string child)
    {
        // Arrange: the shipped catalog and a help command that writes to memory
        var catalog = HelpCatalog.Create(HelpCommand.CreateOptions().GetCatalogConfiguration());
        using var output = new StringWriter();
        using var error = new StringWriter();

        // Act: print the child card
        var answered = HelpCommand.Create(output, error).TryRun(["help", child], out var exitCode);

        // Assert: the card exists below the fixing card and was printed
        Assert.True(answered);
        Assert.Equal(0, exitCode);
        Assert.Equal("fixing", catalog.Find(child)?.ParentId);
        Assert.NotEqual(string.Empty, output.ToString().Trim());
    }

    /// <summary>
    ///     Test that every example of the fixing card can be printed with <c>help fixing --example</c>.
    /// </summary>
    [Fact]
    public void HelpCommand_TryRun_FixingCardExamples_ArePrintedByExampleOption()
    {
        // Arrange: the examples of the shipped fixing card
        var catalog = HelpCatalog.Create(HelpCommand.CreateOptions().GetCatalogConfiguration());
        var examples = catalog.Find("fixing")!.Examples;
        Assert.Contains(examples, example => example.Name == "messy");
        Assert.Contains(examples, example => example.Name == "apply");

        foreach (var example in examples)
        {
            using var output = new StringWriter();
            using var error = new StringWriter();

            // Act: print the example
            var answered = HelpCommand.Create(output, error).TryRun(["help", "fixing", "--example", example.Name], out var exitCode);

            // Assert: the example was printed
            Assert.True(answered);
            Assert.Equal(0, exitCode);
            Assert.NotEqual(string.Empty, output.ToString().Trim());
        }
    }

    /// <summary>
    ///     Test that likely names of a topic, such as <c>format</c> for the output formats and <c>install</c> for
    ///     getting started, print the card of that topic.
    /// </summary>
    /// <param name="name">The name that a user or an agent may try.</param>
    /// <param name="cardId">The id of the card that must be printed.</param>
    [Theory]
    [InlineData("format", "output-formats")]
    [InlineData("formats", "output-formats")]
    [InlineData("output", "output-formats")]
    [InlineData("report", "output-formats")]
    [InlineData("exit-code", "output-formats")]
    [InlineData("install", "getting-started")]
    [InlineData("installation", "getting-started")]
    [InlineData("setup", "getting-started")]
    [InlineData("ci", "getting-started")]
    [InlineData("pip", "getting-started")]
    [InlineData("config", "configuration")]
    [InlineData("presets", "configuration")]
    [InlineData("disable", "directives")]
    [InlineData("migration", "migration")]
    [InlineData("migrate", "migration")]
    [InlineData("python", "migration")]
    [InlineData("yamlfix", "migration")]
    [InlineData("gitignore", "configuration")]
    [InlineData("windows", "new-lines")]
    [InlineData("crlf", "new-lines")]
    public void HelpCommand_TryRun_LikelyTopicName_PrintsTheCard(string name, string cardId)
    {
        // Arrange: a help command that writes to memory, and the title of the expected card
        using var output = new StringWriter();
        using var error = new StringWriter();
        var command = HelpCommand.Create(output, error);
        var catalog = HelpCatalog.Create(HelpCommand.CreateOptions().GetCatalogConfiguration());
        var expected = catalog.Find(cardId);
        Assert.NotNull(expected);

        // Act: ask for the card by the likely name
        var answered = command.TryRun(["help", name], out var exitCode);

        // Assert: the card of the topic was printed
        Assert.True(answered);
        Assert.Equal(0, exitCode);
        Assert.StartsWith($"# {expected.Title}", output.ToString());
    }

    /// <summary>
    ///     Test that the aliases of the topic cards never shadow the name of a yamllint rule or the id of another
    ///     card, so that <c>yamllint help comments</c> can only mean the rule.
    /// </summary>
    [Fact]
    public void HelpCommand_CreateOptions_Aliases_DoNotShadowRuleNamesOrCardIds()
    {
        // Arrange: the cards the tool ships, the names of the 23 rules, and the ids of the cards
        var catalog = HelpCatalog.Create(HelpCommand.CreateOptions().GetCatalogConfiguration());
        var reserved = RuleCatalog.RuleIds.Concat(catalog.Cards.Select(card => card.Id)).ToHashSet(StringComparer.Ordinal);

        // Act: collect the aliases that equal a reserved name
        var clashes = catalog.Cards
            .SelectMany(card => card.Aliases.Select(alias => (card.Id, Alias: alias)))
            .Where(entry => reserved.Contains(entry.Alias))
            .ToList();

        // Assert: no alias is a rule name or a card id
        Assert.Empty(clashes);
    }

    /// <summary>
    ///     Test that when a topic name is wrong, every name in the "Did you mean" suggestion is a name that
    ///     <c>yamllint help</c> accepts.
    /// </summary>
    /// <param name="topic">A topic or alias that the tool accepts; an extra letter makes it a wrong name.</param>
    [Theory]
    [InlineData("output-formats")]
    [InlineData("getting-started")]
    [InlineData("configuration")]
    [InlineData("syntax")]
    [InlineData("line-length")]
    [InlineData("directives")]
    [InlineData("self-validation")]
    [InlineData("command-line")]
    [InlineData("format")]
    [InlineData("install")]
    [InlineData("config")]
    public void HelpCommand_TryRun_WrongTopicName_SuggestsOnlyTopicsThatResolve(string topic)
    {
        // Arrange: a help command that writes to memory, and a name that is one letter off
        using var output = new StringWriter();
        using var error = new StringWriter();
        var command = HelpCommand.Create(output, error);
        var wrong = topic + "x";

        // Act: ask for a topic that does not exist
        var answered = command.TryRun(["help", wrong], out var exitCode);
        var text = $"{output}{error}";
        var suggestions = Regex.Matches(text, "Did you mean '(?:yamllint help )?([^']+)'").Select(match => match.Groups[1].Value).ToList();

        // Assert: the command answered with a failure, there is a suggestion, and each suggestion prints a card
        Assert.True(answered);
        Assert.NotEqual(0, exitCode);
        Assert.NotEmpty(suggestions);
        Assert.All(suggestions, suggestion =>
        {
            using var suggestedOutput = new StringWriter();
            using var suggestedError = new StringWriter();
            var suggested = HelpCommand.Create(suggestedOutput, suggestedError);
            Assert.True(suggested.TryRun(["help", suggestion], out var suggestedExitCode));
            Assert.Equal(0, suggestedExitCode);
        });
    }

    /// <summary>
    ///     Test that the help index and the usage text name the package of the tool and say how to install it, and
    ///     that they warn about the library package and the Python tool of the same name.
    /// </summary>
    [Fact]
    public void HelpCommand_TryRun_HelpVerb_NamesToolPackageAndInstallCommands()
    {
        // Arrange: a help command that writes to memory
        using var output = new StringWriter();
        using var error = new StringWriter();
        var command = HelpCommand.Create(output, error);

        // Act: print the index
        var answered = command.TryRun(["help"], out var exitCode);

        // Assert: the index has the install commands and the warnings
        Assert.True(answered);
        Assert.Equal(0, exitCode);
        var text = output.ToString();
        Assert.Contains("DemaConsulting.YamlLint.Tool", text);
        Assert.Contains("dotnet new tool-manifest", text);
        Assert.Contains("dotnet tool install DemaConsulting.YamlLint.Tool", text);
        Assert.Contains("dotnet tool install --global DemaConsulting.YamlLint.Tool", text);
        Assert.Contains("pip install yamllint", text);
        Assert.Contains("library", text);
    }

    /// <summary>
    ///     Test that the getting-started card tells the reader that the library package and Python's `yamllint` are
    ///     different programs from the tool.
    /// </summary>
    [Fact]
    public void HelpCommand_TryRun_GettingStartedCard_WarnsAboutLibraryPackageAndPythonTool()
    {
        // Arrange: a help command that writes to memory
        using var output = new StringWriter();
        using var error = new StringWriter();
        var command = HelpCommand.Create(output, error);

        // Act: print the getting-started card
        var answered = command.TryRun(["help", "getting-started"], out var exitCode);

        // Assert: both similar names are given, and each is said to be something else
        Assert.True(answered);
        Assert.Equal(0, exitCode);
        var text = string.Join(' ', output.ToString().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        Assert.Contains("Do not install `DemaConsulting.YamlLint` (that is the library for programs)", text);
        Assert.Contains("do not run `pip install yamllint` (that is Python's yamllint, a different program", text);
    }

    /// <summary>
    ///     Test that every install command of the getting-started card installs the tool package, never the library or
    ///     the Python tool, that the card gives both the local and the global form of the install command, and that
    ///     the CI steps use the local tool manifest (restore, then <c>dotnet yamllint</c>) instead of an install.
    /// </summary>
    [Fact]
    public void HelpCommand_CreateOptions_GettingStartedCard_InstallsTheToolPackage()
    {
        // Arrange: the install examples of the shipped getting-started card
        var catalog = HelpCatalog.Create(HelpCommand.CreateOptions().GetCatalogConfiguration());
        var card = catalog.Find("getting-started");
        Assert.NotNull(card);
        var installLines = card.Examples
            .Where(example => example.Name is "install-local" or "install-global")
            .SelectMany(example => example.Content.Split('\n'))
            .Where(line => line.Contains("dotnet tool install", StringComparison.Ordinal))
            .ToList();
        var localExample = card.Examples.Single(example => example.Name == "install-local").Content;
        var globalExample = card.Examples.Single(example => example.Name == "install-global").Content;
        var ciExample = card.Examples.Single(example => example.Name == "ci-steps").Content;

        // Act: find the install lines that do not name the tool package
        var wrong = installLines.Where(line => !line.Contains("DemaConsulting.YamlLint.Tool", StringComparison.Ordinal)).ToList();

        // Assert: there are install lines, each installs the tool package, and both forms are present: the
        // local form without the global switch, and the global form with it; the CI steps use the local tool
        // manifest (restore, then dotnet yamllint) and no global install
        Assert.True(installLines.Count >= 2);
        Assert.Empty(wrong);
        Assert.Contains("dotnet tool install DemaConsulting.YamlLint.Tool", localExample);
        Assert.DoesNotContain("--global", localExample, StringComparison.Ordinal);
        Assert.Contains("dotnet tool install --global DemaConsulting.YamlLint.Tool", globalExample);
        Assert.Contains("run: dotnet tool restore", ciExample, StringComparison.Ordinal);
        Assert.Contains("run: dotnet yamllint --strict .", ciExample, StringComparison.Ordinal);
        Assert.DoesNotContain("--global", ciExample, StringComparison.Ordinal);
        Assert.DoesNotContain("tool install", ciExample, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that every card carries at least one purpose tag and no tag outside the closed vocabulary.
    /// </summary>
    [Fact]
    public void HelpCommand_CreateOptions_EveryCard_HasPurposeTagFromTheVocabulary()
    {
        // Arrange: the cards the tool ships, the purpose tags, and the tag that marks rule cards
        string[] purposeTags = ["tutorial", "reference", "troubleshooting"];
        string[] vocabulary = [.. purposeTags, "rule"];
        var catalog = HelpCatalog.Create(HelpCommand.CreateOptions().GetCatalogConfiguration());

        // Act: read the tags of every card
        var cards = catalog.Cards.ToList();

        // Assert: there are cards, each has a purpose tag, and each tag is a purpose tag or the rule tag
        Assert.NotEmpty(cards);
        Assert.All(cards, card => Assert.Contains(card.Tags, tag => purposeTags.Contains(tag)));
        Assert.All(cards, card => Assert.All(card.Tags, tag => Assert.Contains(tag, vocabulary)));
    }

    /// <summary>
    ///     Test that the help command prints the card of the <c>syntax</c> problem and that the card carries the
    ///     rule tag.
    /// </summary>
    [Fact]
    public void HelpCommand_TryRun_SyntaxCard_PrintsTheCardWithTheRuleTag()
    {
        // Arrange: a help command that writes to memory, and the shipped catalog
        using var output = new StringWriter();
        using var error = new StringWriter();
        var command = HelpCommand.Create(output, error);
        var card = HelpCatalog.Create(HelpCommand.CreateOptions().GetCatalogConfiguration()).Find("syntax");

        // Act: run "help syntax"
        var answered = command.TryRun(["help", "syntax"], out var exitCode);

        // Assert: the card was printed with its fix guidance, and it is a root card tagged as a rule card
        Assert.True(answered);
        Assert.Equal(0, exitCode);
        Assert.Contains("How to fix", output.ToString());
        Assert.NotNull(card);
        Assert.Null(card.ParentId);
        Assert.Contains("rule", card.Tags);
    }

    /// <summary>
    ///     Test that every card prints in lines no wider than the maximum line width.
    /// </summary>
    [Fact]
    public void HelpCommand_TryRun_EveryCard_FitsMaximumLineWidth()
    {
        // Arrange: the cards the tool ships
        var catalog = HelpCatalog.Create(HelpCommand.CreateOptions().GetCatalogConfiguration());

        // Act: print every card with the shipped options but a fixed version, with its links and tokens
        // expanded, and measure its widest line
        var widths = catalog.Cards.Select(card =>
        {
            using var output = new StringWriter();
            using var error = new StringWriter();
            var shipped = HelpCommand.CreateOptions(output, error);
            var cli = HelpCli.Create(new HelpCliOptions
            {
                ToolName = shipped.ToolName,
                Version = RepresentativeVersion,
                ConfigureCatalog = shipped.ConfigureCatalog,
                CommandTemplate = shipped.CommandTemplate,
                DefaultWidth = shipped.DefaultWidth,
                Output = output,
                Error = error
            });
            var answered = cli.TryRun(["help", card.Id], out var exitCode);
            return (card.Id, Answered: answered, ExitCode: exitCode, Width: output.ToString().Split('\n').Max(line => line.TrimEnd('\r').Length));
        }).ToList();

        // Assert: every card was answered with exit code 0, and none has a line wider than the maximum
        Assert.NotEmpty(widths);
        Assert.All(widths, width =>
        {
            Assert.True(width.Answered, $"Card '{width.Id}' was not answered.");
            Assert.Equal(0, width.ExitCode);
            Assert.True(
                width.Width <= MaxLineWidth,
                $"Card '{width.Id}' has a line of {width.Width} characters; the maximum is {MaxLineWidth}.");
        });
    }

    /// <summary>
    ///     Test that every card printed at the terminal width of 80 columns has no prose line wider than 80
    ///     columns; lines inside fenced code blocks keep their breaks and are left to the 120-column test.
    /// </summary>
    [Fact]
    public void HelpCommand_TryRun_EveryCardAtTerminalWidth_ProseFitsTerminalWidth()
    {
        // Arrange: the cards the tool ships
        var catalog = HelpCatalog.Create(HelpCommand.CreateOptions().GetCatalogConfiguration());

        // Act: print every card in text format at the terminal width with a fixed version, and collect
        // the lines outside fenced code blocks that are wider than the terminal
        var results = catalog.Cards.Select(card =>
        {
            using var output = new StringWriter();
            using var error = new StringWriter();
            var shipped = HelpCommand.CreateOptions(output, error);
            var cli = HelpCli.Create(new HelpCliOptions
            {
                ToolName = shipped.ToolName,
                Version = RepresentativeVersion,
                ConfigureCatalog = shipped.ConfigureCatalog,
                CommandTemplate = shipped.CommandTemplate,
                DefaultWidth = shipped.DefaultWidth,
                Output = output,
                Error = error
            });
            var answered = cli.TryRun(
                ["help", card.Id, "--width", TerminalWidth.ToString(CultureInfo.InvariantCulture)],
                out var exitCode);
            return (card.Id, Answered: answered, ExitCode: exitCode, WideLines: FindWideProseLines(output.ToString()));
        }).ToList();

        // Assert: every card was answered and printed, and none has a prose line wider than the terminal
        Assert.NotEmpty(results);
        Assert.All(results, result =>
        {
            Assert.True(result.Answered, $"Card '{result.Id}' was not answered.");
            Assert.Equal(0, result.ExitCode);
            Assert.True(
                result.WideLines.Count == 0,
                $"Card '{result.Id}' has prose lines wider than {TerminalWidth} columns:\n"
                + string.Join("\n", result.WideLines));
        });
    }

    /// <summary>
    ///     Finds the lines of printed help text that are outside fenced code blocks and wider than the
    ///     terminal width.
    /// </summary>
    /// <param name="text">The printed help text.</param>
    /// <returns>The wide prose lines, in order.</returns>
    private static List<string> FindWideProseLines(string text)
    {
        var wideLines = new List<string>();
        var inFence = false;
        foreach (var rawLine in text.Split('\n'))
        {
            var line = rawLine.TrimEnd('\r');
            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal))
            {
                inFence = !inFence;
                continue;
            }

            if (!inFence && line.Length > TerminalWidth)
            {
                wideLines.Add(line);
            }
        }

        return wideLines;
    }
}
