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

        // Assert: the command answered, succeeded, and listed every root topic with its command
        Assert.True(answered);
        Assert.Equal(0, exitCode);
        foreach (var topic in HelpCommand.RootCardIds)
        {
            Assert.Contains($"{HelpCommand.ToolName} help {topic}", output.ToString());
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
    ///     Test that the root cards are the thirteen topics of the tool, and that the catalog shows exactly them.
    /// </summary>
    [Fact]
    public void HelpCommand_RootCardIds_ShippedCatalog_AreTheThirteenTopics()
    {
        // Arrange: the topics that the tool must offer and the catalog it ships
        string[] expected =
        [
            "getting-started", "command-line", "configuration", "directives", "output-formats", "rules", "syntax",
            "self-validation", "line-length", "trailing-spaces", "new-line-at-end-of-file", "new-lines", "empty-lines"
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
    ///     Test that the rules card lists all 23 yamllint rules, and marks exactly the implemented ones as
    ///     checked; the library is the source of truth, so a rule that becomes implemented fails here until
    ///     the card says so.
    /// </summary>
    [Fact]
    public void HelpCommand_CreateOptions_RulesCard_ListsEveryRuleWithItsStatus()
    {
        // Arrange: the body of the rules card
        var catalog = HelpCatalog.Create(HelpCommand.CreateOptions().GetCatalogConfiguration());
        var card = catalog.Find("rules");
        Assert.NotNull(card);
        var rows = card.Body.Split('\n').Where(line => line.StartsWith("| `", StringComparison.Ordinal)).ToList();

        // Act: find the table row of each rule
        var found = RuleCatalog.RuleIds
            .Select(id => (Id: id, Row: rows.SingleOrDefault(row => row.StartsWith($"| `{id}` |", StringComparison.Ordinal))))
            .ToList();

        // Assert: every rule has one row, and the last column says "yes" only for the implemented rules
        Assert.Equal(23, found.Count);
        Assert.All(found, entry =>
        {
            Assert.NotNull(entry.Row);
            var status = entry.Row.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)[^1];
            Assert.Equal(RuleCatalog.IsImplemented(entry.Id), status.StartsWith("yes", StringComparison.Ordinal));
            Assert.Equal(!RuleCatalog.IsImplemented(entry.Id), status.StartsWith("not yet", StringComparison.Ordinal));
        });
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
}
