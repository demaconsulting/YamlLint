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

namespace DemaConsulting.YamlLint.Verify.Cli;

/// <summary>
///     What the verifier checks.
/// </summary>
internal enum VerifyMode
{
    /// <summary>
    ///     Compare the problems of the linter with the problems of Python yamllint.
    /// </summary>
    LintDiff,

    /// <summary>
    ///     Fix every file and check that the fix keeps the data and the comments, is stable and leaves the file clean.
    /// </summary>
    FixCheck
}

/// <summary>
///     The parsed command line of the verifier.
/// </summary>
/// <remarks>
///     The first argument is the mode (<c>lint-diff</c> or <c>fix-check</c>); the other positional arguments are
///     directories or files. Nothing here touches the file system; <see cref="Parse"/> only validates the shape of
///     the arguments.
/// </remarks>
internal sealed class VerifyOptions
{
    /// <summary>
    ///     The default root of the DEMA Consulting build tool repositories for <c>--dema</c>.
    /// </summary>
    public const string DefaultDemaRoot = @"C:\work\DemaConsulting\BuildTools";

    /// <summary>
    ///     The default value of <see cref="Fixer"/>: the fixer of the library, reached through the adapter.
    /// </summary>
    public const string LibraryFixer = "library";

    /// <summary>
    ///     The value of <see cref="Fixer"/> for the fixer that changes nothing (a smoke test of the checks).
    /// </summary>
    public const string IdentityFixer = "identity";

    /// <summary>
    ///     The usage text.
    /// </summary>
    public const string Usage = """
        YamlLint.Verify - verifies the YamlLint library against Python yamllint and against its own fixer.

        Usage: dotnet run --project tools/YamlLint.Verify -- <lint-diff|fix-check> <dir-or-file>... [options]

        lint-diff   Lints every file with the library and with Python yamllint (-f parsable) under the same
                    configurations and reports, per rule, the problems both report (matches), only the library
                    reports (ours-only) and only yamllint reports (theirs-only). Files that either side calls
                    invalid YAML are bucketed separately. Crashes and timeouts are failures.
        fix-check   Fixes every file in memory (nothing is ever written to an input) and checks that the loaded
                    data is unchanged (the YamlDotNet representation and Python PyYAML), that the comments are
                    preserved, that a second fix changes nothing and that the result lints clean. Invalid YAML is
                    only checked for crashes. The fixer is reached through YamlFixerAdapter.

        Arguments:
          <dir-or-file>              Directories and files. Folders named generated, node_modules, bin, obj, .git,
                                     .venv, .clones, TestResults and .agent-logs below a directory are skipped.
                                     Files with the extension .yaml or .yml are verified.

        Options:
          --config <name|file>       A configuration for both linters (repeatable). 'default' and 'relaxed' are the
                                     presets, 'repo' is the .yamllint.yaml in the current directory, anything else
                                     is a configuration file. Default: default, relaxed and repo.
          --python <path>            The Python interpreter that has yamllint (and PyYAML) installed (default python).
          --suppressions <file>      Known intended differences with their reasons (JSON). Default:
                                     tools/YamlLint.Verify/suppressions.json when it exists.
          --only <text>              Only files whose path contains the text (repeatable, ignoring case); a corpus
                                     source name such as yaml-test-suite selects that source.
          --max-files <n>            Verify a deterministic subset of n files.
          --dema                     Add every Git repository found under the DEMA root (read-only).
          --dema-root <dir>          The DEMA root (default C:\work\DemaConsulting\BuildTools).
          --fixer <library|identity> fix-check only: the adapter of the library fixer (default) or a fixer that
                                     changes nothing, to test the checks themselves.
          --unsafe-fixes             fix-check only: also run the unsafe fixes (truthy, octal-values, float-values,
                                     key-ordering). The data must still be unchanged for YAML 1.1 (both loaders);
                                     the YAML 1.2 check, which the safe run also makes, is skipped.
          --report <file>            Write a Markdown report of the run to this file.
          --jobs <n>                 Degree of parallelism (default: processor count).
          --timeout <seconds>        Per file and configuration (default 120).
          --max-listed <n>           The longest list of examples per rule and kind in the reports (default 15).
          -h, --help                 Show this help.

        Exit code: 0 no unexpected difference, 1 at least one unexpected difference, crash or timeout,
        2 usage or setup error.
        """;

    /// <summary>
    ///     Gets or sets the mode.
    /// </summary>
    public VerifyMode Mode { get; set; } = VerifyMode.LintDiff;

    /// <summary>
    ///     Gets the directories and files to verify.
    /// </summary>
    public List<string> Paths { get; } = [];

    /// <summary>
    ///     Gets the configurations, as given; empty selects the defaults.
    /// </summary>
    public List<string> Configs { get; } = [];

    /// <summary>
    ///     Gets or sets the Python interpreter.
    /// </summary>
    public string Python { get; set; } = "python";

    /// <summary>
    ///     Gets or sets the suppression file, or <see langword="null"/> for the default location.
    /// </summary>
    public string? SuppressionsFile { get; set; }

    /// <summary>
    ///     Gets the texts that select files by their path.
    /// </summary>
    public List<string> Only { get; } = [];

    /// <summary>
    ///     Gets or sets the size of the deterministic subset, or <see langword="null"/> for every file.
    /// </summary>
    public int? MaxFiles { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the DEMA repositories are added.
    /// </summary>
    public bool Dema { get; set; }

    /// <summary>
    ///     Gets or sets the root of the DEMA repositories.
    /// </summary>
    public string DemaRoot { get; set; } = DefaultDemaRoot;

    /// <summary>
    ///     Gets or sets the fixer of fix-check: <see cref="LibraryFixer"/> or <see cref="IdentityFixer"/>.
    /// </summary>
    public string Fixer { get; set; } = LibraryFixer;

    /// <summary>
    ///     Gets or sets a value indicating whether fix-check also runs the unsafe fixes of the library.
    /// </summary>
    public bool UnsafeFixes { get; set; }

    /// <summary>
    ///     Gets or sets the path of the Markdown report, or <see langword="null"/> for none.
    /// </summary>
    public string? ReportPath { get; set; }

    /// <summary>
    ///     Gets or sets the degree of parallelism.
    /// </summary>
    public int Jobs { get; set; } = Environment.ProcessorCount;

    /// <summary>
    ///     Gets or sets the time limit per file and configuration in seconds.
    /// </summary>
    public int TimeoutSeconds { get; set; } = 120;

    /// <summary>
    ///     Gets or sets the longest list of examples per rule and kind in the reports.
    /// </summary>
    public int MaxListed { get; set; } = 15;

    /// <summary>
    ///     Gets or sets a value indicating whether the help text was requested.
    /// </summary>
    public bool Help { get; set; }

    /// <summary>
    ///     Parses the command line.
    /// </summary>
    /// <param name="args">The arguments. Must not be null.</param>
    /// <returns>The options.</returns>
    /// <exception cref="UsageException">Thrown when an argument is unknown, lacks its value or is out of range.</exception>
    public static VerifyOptions Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        var options = new VerifyOptions();
        var modeSeen = false;
        for (var i = 0; i < args.Count; i++)
        {
            var arg = args[i];
            switch (arg)
            {
                case "-h" or "--help" or "-?":
                    options.Help = true;
                    break;
                case "--dema":
                    options.Dema = true;
                    break;
                case "--config":
                    options.Configs.Add(Value(args, ref i, arg));
                    break;
                case "--python":
                    options.Python = Value(args, ref i, arg);
                    break;
                case "--suppressions":
                    options.SuppressionsFile = Value(args, ref i, arg);
                    break;
                case "--only":
                    options.Only.Add(Value(args, ref i, arg));
                    break;
                case "--max-files":
                    options.MaxFiles = Number(Value(args, ref i, arg), arg);
                    break;
                case "--dema-root":
                    options.DemaRoot = Value(args, ref i, arg);
                    break;
                case "--fixer":
                    options.Fixer = ParseFixer(Value(args, ref i, arg));
                    break;
                case "--unsafe-fixes":
                    options.UnsafeFixes = true;
                    break;
                case "--report":
                    options.ReportPath = Value(args, ref i, arg);
                    break;
                case "--jobs":
                    options.Jobs = Number(Value(args, ref i, arg), arg);
                    break;
                case "--timeout":
                    options.TimeoutSeconds = Number(Value(args, ref i, arg), arg);
                    break;
                case "--max-listed":
                    options.MaxListed = Number(Value(args, ref i, arg), arg);
                    break;
                default:
                    if (arg.StartsWith('-') && arg.Length > 1)
                    {
                        throw new UsageException($"Unknown option '{arg}'.");
                    }

                    // The first positional argument is the mode
                    if (!modeSeen)
                    {
                        options.Mode = ParseMode(arg);
                        modeSeen = true;
                    }
                    else
                    {
                        options.Paths.Add(arg);
                    }

                    break;
            }
        }

        if (!options.Help && !modeSeen)
        {
            throw new UsageException("The mode is missing: use lint-diff or fix-check.");
        }

        if (!options.Help && options.Paths.Count == 0 && !options.Dema)
        {
            throw new UsageException("No directory or file given; name the corpus folder (.corpus) or use --dema.");
        }

        return options;
    }

    /// <summary>
    ///     Parses the name of a mode.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The mode.</returns>
    /// <exception cref="UsageException">Thrown when the text is not a mode.</exception>
    private static VerifyMode ParseMode(string text) => text switch
    {
        "lint-diff" => VerifyMode.LintDiff,
        "fix-check" => VerifyMode.FixCheck,
        _ => throw new UsageException($"Unknown mode '{text}': use lint-diff or fix-check.")
    };

    /// <summary>
    ///     Validates the name of a fixer.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The name.</returns>
    /// <exception cref="UsageException">Thrown when the text is not a fixer.</exception>
    private static string ParseFixer(string text) => text switch
    {
        LibraryFixer or IdentityFixer => text,
        _ => throw new UsageException($"Unknown fixer '{text}': use {LibraryFixer} or {IdentityFixer}.")
    };

    /// <summary>
    ///     Reads the value that follows an option.
    /// </summary>
    /// <param name="args">The arguments.</param>
    /// <param name="index">The index of the option; moved to the value.</param>
    /// <param name="name">The option.</param>
    /// <returns>The value.</returns>
    /// <exception cref="UsageException">Thrown when the option is the last argument.</exception>
    private static string Value(IReadOnlyList<string> args, ref int index, string name)
    {
        if (index + 1 >= args.Count)
        {
            throw new UsageException($"Option '{name}' needs a value.");
        }

        index++;
        return args[index];
    }

    /// <summary>
    ///     Parses a positive number.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="name">The option, for the message.</param>
    /// <returns>The number, at least 1.</returns>
    /// <exception cref="UsageException">Thrown when the text is not a positive integer.</exception>
    private static int Number(string text, string name)
    {
        if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number) || number < 1)
        {
            throw new UsageException($"Option '{name}' needs a positive whole number, not '{text}'.");
        }

        return number;
    }
}
