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

using System.Reflection;
using DemaConsulting.YamlLint.Tool.Cli;
using DemaConsulting.YamlLint.Tool.SelfTest;

namespace DemaConsulting.YamlLint.Tool;

/// <summary>
///     Main program entry point for the YamlLint Tool.
/// </summary>
internal static class Program
{
    /// <summary>
    ///     Gets the application version string.
    /// </summary>
    /// <remarks>
    ///     The version is read from the <see cref="AssemblyInformationalVersionAttribute"/> via
    ///     reflection on every access. There is no caching; callers that need the value more than
    ///     once should store the result locally.
    /// </remarks>
    public static string Version
    {
        get
        {
            // Get the assembly containing this program
            var assembly = typeof(Program).Assembly;

            // Try to get version from assembly attributes, fallback to AssemblyVersion, or default to 0.0.0
            return assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                   ?? assembly.GetName().Version?.ToString()
                   ?? "0.0.0";
        }
    }

    /// <summary>
    ///     Main entry point for the YamlLint Tool.
    /// </summary>
    /// <param name="args">Command-line arguments.</param>
    /// <returns>Exit code: 0 for success; 1 for errors, failures, or invalid arguments; 2 for warnings only with <c>--strict</c>.</returns>
    /// <exception cref="Exception">Thrown when an unexpected error occurs; re-thrown after writing to stderr.</exception>
    /// <remarks>
    ///     <para>
    ///         The <c>help</c> command is answered first, by <see cref="HelpCommand"/>, before the
    ///         command-line options are parsed: <c>help</c> is a command and not an option, so
    ///         <see cref="Context.Create(string[])"/> would reject it. Its exit code is returned as is.
    ///     </para>
    ///     <para>
    ///         Expected failures (see <see cref="IsExpectedError"/>) have their messages written to
    ///         stderr as <c>Error: {message}</c>, and exit code 1 is returned without a stack trace. Any
    ///         other exception is written to stderr and then re-thrown so that the runtime can record it
    ///         in event logs.
    ///     </para>
    /// </remarks>
    public static int Main(string[] args)
    {
        try
        {
            // Answer the help command before the options are parsed
            if (HelpCommand.Default.TryRun(args, out var helpExitCode))
            {
                return helpExitCode;
            }

            // Create context from command-line arguments
            using var context = Context.Create(args);

            // Ctrl+C cancels the run instead of ending the process, so that output is flushed and a message is printed
            using var cancellation = new CancellationTokenSource();
            void OnCancelKeyPress(object? sender, ConsoleCancelEventArgs e) =>
                RequestCancellation(cancellation, cancel => e.Cancel = cancel);

            Console.CancelKeyPress += OnCancelKeyPress;
            try
            {
                // Run the program logic
                RunWithCancellation(context, cancellation.Token);
            }
            finally
            {
                Console.CancelKeyPress -= OnCancelKeyPress;
            }

            // Return the exit code from the context
            return context.ExitCode;
        }
        catch (Exception ex) when (IsExpectedError(ex))
        {
            // Print expected failures (bad arguments, file or data problems) and return error code
            Console.Error.WriteLine($"Error: {ex.Message}");
            return 1;
        }
        catch (Exception ex)
        {
            // Print unexpected exceptions and re-throw to generate event logs
            Console.Error.WriteLine($"Unexpected error: {ex.Message}");
            throw;
        }
    }

    /// <summary>
    ///     Determines whether an exception is an expected failure that is reported as a plain error.
    /// </summary>
    /// <param name="ex">The exception that reached <see cref="Main"/>. Must not be null.</param>
    /// <returns>
    ///     <see langword="true"/> for argument and operation errors, file-system errors
    ///     (<see cref="IOException"/> and its subclasses, <see cref="UnauthorizedAccessException"/>), and
    ///     bad-data errors (<see cref="FormatException"/>, <see cref="InvalidDataException"/>);
    ///     otherwise <see langword="false"/>.
    /// </returns>
    /// <remarks>
    ///     These failures come from what the user supplied (arguments, files, data) or from the
    ///     environment (for example a standard output that can no longer be written), so a one-line
    ///     <c>Error:</c> message and exit code 1 serve the user better than a stack trace and a runtime
    ///     crash code. The tool parses its own arguments (<see cref="ArgumentException"/>) and makes no
    ///     network calls. YAML is parsed only by the library, which reports parse failures as problems and
    ///     never throws a parser exception, so no YamlDotNet exception is listed: one reaching
    ///     <see cref="Main"/> would be a defect and stays on the unexpected-error path. Stateless and
    ///     thread-safe.
    /// </remarks>
    internal static bool IsExpectedError(Exception ex) =>
        ex is ArgumentException
            or InvalidOperationException
            or IOException
            or UnauthorizedAccessException
            or FormatException
            or InvalidDataException;

    /// <summary>
    ///     Handles a Ctrl+C request: keeps the process alive and cancels the run.
    /// </summary>
    /// <param name="cancellation">The source of the token that the run observes.</param>
    /// <param name="setProcessCancel">
    ///     Receives <see langword="true"/> so that the console does not end the process; the handler of
    ///     <see cref="Console.CancelKeyPress"/> passes <see cref="ConsoleCancelEventArgs.Cancel"/> here.
    /// </param>
    /// <remarks>
    ///     A separate method so that the cancellation path can be verified without raising a console event.
    /// </remarks>
    internal static void RequestCancellation(CancellationTokenSource cancellation, Action<bool> setProcessCancel)
    {
        ArgumentNullException.ThrowIfNull(cancellation);
        ArgumentNullException.ThrowIfNull(setProcessCancel);

        // End the run through the token so that output is flushed and the cancellation is reported
        setProcessCancel(true);
        cancellation.Cancel();
    }

    /// <summary>
    ///     Runs the program logic based on the provided context, without a way to cancel it.
    /// </summary>
    /// <param name="context">The context containing command line arguments and program state.</param>
    public static void Run(Context context) => RunWithCancellation(context, CancellationToken.None);

    /// <summary>
    ///     Runs the program logic based on the provided context.
    /// </summary>
    /// <param name="context">The context containing command line arguments and program state.</param>
    /// <param name="cancellationToken">A token that cancels a lint run.</param>
    /// <remarks>
    ///     Dispatch is priority-ordered: version check first, then help, then self-validation,
    ///     then linting. Only the highest-priority matching action is executed per invocation. The banner
    ///     is printed for help and self-validation only: a lint run prints nothing but its report, so
    ///     that the report can be parsed.
    /// </remarks>
    public static void RunWithCancellation(Context context, CancellationToken cancellationToken)
    {
        // Fail at the call, not deep inside a handler, when the caller gives no context
        ArgumentNullException.ThrowIfNull(context);

        // Priority 1: Version query
        if (context.Version)
        {
            context.WriteLine(Version);
            return;
        }

        // Priority 2: Help
        if (context.Help)
        {
            PrintBanner(context);
            PrintHelp(context);
            return;
        }

        // Priority 3: Self-Validation
        if (context.Validate)
        {
            PrintBanner(context);
            Validation.Run(context);
            return;
        }

        // Priority 4: Lint (or, with --fix, fix) the files (no banner)
        LintCommand.RunWithCancellation(context, cancellationToken);
    }

    /// <summary>
    ///     Prints the application banner.
    /// </summary>
    /// <param name="context">The context for output.</param>
    private static void PrintBanner(Context context)
    {
        context.WriteLine($"YamlLint Tool version {Version}");
        context.WriteLine("NuGet package: DemaConsulting.YamlLint.Tool (command: yamllint)");
        context.WriteLine("Copyright (c) DEMA Consulting");
        context.WriteLine("");
    }

    /// <summary>
    ///     Prints usage information, ending with a pointer to the built-in help topics.
    /// </summary>
    /// <param name="context">The context for output.</param>
    private static void PrintHelp(Context context)
    {
        context.WriteLine($"Usage: {HelpCommand.ToolName} [options] [paths...]");
        context.WriteLine($"       {HelpCommand.ToolName} help [topic]");
        context.WriteLine("");
        context.WriteLine("Lints the YAML files in the given files and directories (default: the current directory),");
        context.WriteLine("or with --fix fixes the problems that have a fix, without changing what the YAML loads to.");
        context.WriteLine("");
        context.WriteLine("Options:");
        context.WriteLine("  -c, --config <file>        Use this configuration file");
        context.WriteLine("  -d, --config-data <data>   Use this preset (default, relaxed) or YAML configuration");
        context.WriteLine("  -f, --format <format>      Report format: auto, standard, parsable, github, json (default: auto)");
        context.WriteLine("  -s, --strict               Exit with code 2 when only warnings are found");
        context.WriteLine("  --no-warnings              Do not report warnings");
        context.WriteLine("  --fix                      Fix the problems that have a fix, and report the others");
        context.WriteLine("  --unsafe-fixes             With --fix: also run the unsafe fixes (values, key order, folded quoted text)");
        context.WriteLine("  --dry-run                  With --fix: show the changes as a diff and write nothing; exit 1 if any");
        context.WriteLine("  --list-files               List the files that would be linted, and exit");
        context.WriteLine("  -v, --version              Display version information");
        context.WriteLine("  -?, -h, --help             Display this help message");
        context.WriteLine("  --silent                   Suppress console output");
        context.WriteLine("  --validate                 Run self-validation");
        context.WriteLine("  --results, --result <file> Write validation results to file (.trx or .xml)");
        context.WriteLine("  --depth <#>                Set heading depth for markdown output (default: 1)");
        context.WriteLine("  --log <file>               Write output to log file");
        context.WriteLine("  --                         End of options; the arguments that follow are paths");
        context.WriteLine("");
        context.WriteLine("Exit codes: 0 no errors, 1 errors or failures, 2 warnings only with --strict.");
        context.WriteLine("");
        context.WriteLine(HelpCommand.InstallHeading);
        foreach (var line in HelpCommand.InstallLines)
        {
            context.WriteLine($"  {line}");
        }

        context.WriteLine("");
        context.WriteLine(HelpCommand.Default.Footer);
    }
}
