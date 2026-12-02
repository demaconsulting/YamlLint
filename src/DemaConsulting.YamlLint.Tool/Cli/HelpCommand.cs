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

using DemaConsulting.HelpCards.Integration;
using DemaConsulting.HelpCards.Loading;

namespace DemaConsulting.YamlLint.Tool.Cli;

/// <summary>
///     Answers the <c>yamllint help</c> command from the help cards embedded in the tool assembly.
/// </summary>
/// <remarks>
///     The only unit that references HelpCards. Creating an instance performs no I/O, and the catalog is
///     built only when the first argument is <c>help</c>. The exit codes and the bypass of <see cref="Context"/>
///     are described in the HelpCommand design.
/// </remarks>
internal sealed class HelpCommand
{
    /// <summary>
    ///     The name of the tool as the user types it; the usage lines and the <c>{{tool}}</c> token use it.
    /// </summary>
    internal const string ToolName = "yamllint";

    /// <summary>
    ///     Ids of the root cards: the topics that <c>yamllint help</c> lists. A missing or extra root card
    ///     fails the catalog.
    /// </summary>
    internal static readonly string[] RootCardIds =
    [
        "getting-started", "command-line", "configuration", "directives", "output-formats", "rules", "syntax",
        "self-validation", "fixing", "line-length", "trailing-spaces", "new-line-at-end-of-file", "new-lines",
        "empty-lines", "document-start", "document-end", "colons", "commas", "hyphens", "braces", "brackets",
        "comments", "comments-indentation", "indentation", "truthy", "octal-values", "float-values", "empty-values",
        "anchors", "key-duplicates", "key-ordering", "quoted-strings", "migration"
    ];

    /// <summary>
    ///     The install instructions, as lines of the usage text and of the help index: the package id of the tool
    ///     (not of the library, and not Python's tool of the same name), the local-manifest and the global install.
    /// </summary>
    internal static readonly string[] InstallLines =
    [
        "dotnet new tool-manifest",
        "dotnet tool install DemaConsulting.YamlLint.Tool",
        "dotnet yamllint [options] [paths...]",
        "In CI, or for one machine, install it globally and run 'yamllint':",
        "dotnet tool install --global DemaConsulting.YamlLint.Tool",
        "DemaConsulting.YamlLint is the library, not the tool.",
        "'pip install yamllint' is Python's yamllint, a different program."
    ];

    /// <summary>
    ///     The heading of the install instructions.
    /// </summary>
    internal const string InstallHeading = "Install (NuGet package DemaConsulting.YamlLint.Tool):";

    /// <summary>
    ///     The purpose tags: every card carries at least one of these.
    /// </summary>
    private static readonly string[] PurposeTags = ["tutorial", "reference", "troubleshooting"];

    /// <summary>
    ///     The closed tag vocabulary: the purpose tags and <c>rule</c>, which marks the card of a lint rule
    ///     (and of the <c>syntax</c> pseudo rule) so that <c>yamllint help --tag rule</c> lists them.
    /// </summary>
    private static readonly string[] AllowedTags = [.. PurposeTags, "rule"];

    /// <summary>
    ///     The cards embedded in the tool assembly; declared before <see cref="Default"/> so that it is
    ///     initialized first. Creating the source reads nothing.
    /// </summary>
    private static readonly HelpSource Cards = HelpSource.FromAssembly(typeof(HelpCommand).Assembly);

    /// <summary>
    ///     The underlying command-line helper.
    /// </summary>
    private readonly HelpCli _cli;

    /// <summary>
    ///     Initializes a new instance of the <see cref="HelpCommand"/> class.
    /// </summary>
    /// <param name="output">The writer for output, or <see langword="null"/> for the console output.</param>
    /// <param name="error">The writer for errors, or <see langword="null"/> for the console error.</param>
    private HelpCommand(TextWriter? output, TextWriter? error) =>
        _cli = HelpCli.Create(CreateOptions(output, error));

    /// <summary>
    ///     Gets the instance used by the tool, which writes to the console.
    /// </summary>
    internal static HelpCommand Default { get; } = new(null, null);

    /// <summary>
    ///     Gets the sentence that ends the usage text and points to <c>yamllint help</c>.
    /// </summary>
    public string Footer => _cli.Footer;

    /// <summary>
    ///     Creates the options of the command-line helper; tests build the shipped catalog from
    ///     <see cref="HelpCliOptions.GetCatalogConfiguration"/>.
    /// </summary>
    /// <param name="output">The writer for output, or <see langword="null"/> for the console output.</param>
    /// <param name="error">The writer for errors, or <see langword="null"/> for the console error.</param>
    /// <returns>The options.</returns>
    internal static HelpCliOptions CreateOptions(TextWriter? output = null, TextWriter? error = null) =>
        new()
        {
            ToolName = ToolName,
            Version = Program.Version,
            ConfigureCatalog = (builder, _) => builder
                .AddSource(Cards)
                .TagVocabulary(AllowedTags, PurposeTags)
                .ExpectedRoots(RootCardIds),
            UsageLines = [$"{ToolName} help [topic]", $"{ToolName} help --search <words>"],
            IndexPreamble = $"Start with '{ToolName} help getting-started'.",
            IndexSections = [new HelpCliSection(InstallHeading, InstallLines)],
            Output = output,
            Error = error
        };

    /// <summary>
    ///     Creates a help command that writes to the given writers.
    /// </summary>
    /// <param name="output">The writer for output.</param>
    /// <param name="error">The writer for errors.</param>
    /// <returns>The new help command.</returns>
    internal static HelpCommand Create(TextWriter output, TextWriter error) => new(output, error);

    /// <summary>
    ///     Runs the help command when the first argument is <c>help</c>.
    /// </summary>
    /// <param name="args">The command-line arguments of the tool.</param>
    /// <param name="exitCode">Receives the exit code when the command was answered.</param>
    /// <returns>
    ///     <see langword="true"/> when the command was answered; <see langword="false"/> when the tool should
    ///     continue with its own option parser.
    /// </returns>
    public bool TryRun(string[] args, out int exitCode) => _cli.TryRun(args, out exitCode);
}
