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

using DemaConsulting.YamlLint.Tool.Utilities;

namespace DemaConsulting.YamlLint.Tool.Cli;

/// <summary>
///     Context class that handles command-line arguments and program output.
/// </summary>
internal sealed class Context : IDisposable
{
    /// <summary>
    ///     Log file stream writer (if logging is enabled).
    /// </summary>
    private StreamWriter? _logWriter;

    /// <summary>
    ///     Indicates whether errors have been reported.
    /// </summary>
    private bool _hasErrors;

    /// <summary>
    ///     The exit code that was requested with <see cref="RequestExitCode"/>.
    /// </summary>
    private int _requestedExitCode;

    /// <summary>
    ///     Gets a value indicating whether the version flag was specified.
    /// </summary>
    public bool Version { get; private init; }

    /// <summary>
    ///     Gets a value indicating whether the help flag was specified.
    /// </summary>
    public bool Help { get; private init; }

    /// <summary>
    ///     Gets a value indicating whether the silent flag was specified.
    /// </summary>
    public bool Silent { get; private init; }

    /// <summary>
    ///     Gets a value indicating whether the validate flag was specified.
    /// </summary>
    public bool Validate { get; private init; }

    /// <summary>
    ///     Gets the validation results file path.
    /// </summary>
    public string? ResultsFile { get; private init; }

    /// <summary>
    ///     Gets the heading depth for markdown output (default is 1).
    /// </summary>
    public int HeadingDepth { get; private init; } = 1;

    /// <summary>
    ///     Gets the files and directories to lint, in the order given; empty when the current directory is
    ///     to be linted.
    /// </summary>
    public IReadOnlyList<string> Paths { get; private init; } = [];

    /// <summary>
    ///     Gets the path of the configuration file given with <c>--config</c>, or <see langword="null"/>.
    /// </summary>
    public string? ConfigFile { get; private init; }

    /// <summary>
    ///     Gets the configuration data (a preset name or YAML text) given with <c>--config-data</c>, or
    ///     <see langword="null"/>.
    /// </summary>
    public string? ConfigData { get; private init; }

    /// <summary>
    ///     Gets the format of the problem report. Without <c>--format</c>, or with <c>--format auto</c>, it is
    ///     <see cref="OutputFormat.GitHub"/> when the run is under GitHub Actions and
    ///     <see cref="OutputFormat.Standard"/> otherwise.
    /// </summary>
    public OutputFormat Format { get; private init; } = OutputFormat.Standard;

    /// <summary>
    ///     Gets a value indicating whether warnings alone fail the run (exit code 2).
    /// </summary>
    public bool Strict { get; private init; }

    /// <summary>
    ///     Gets a value indicating whether warnings are left out of the report and of the exit code.
    /// </summary>
    public bool NoWarnings { get; private init; }

    /// <summary>
    ///     Gets a value indicating whether the files that would be linted are listed instead of linted.
    /// </summary>
    public bool ListFiles { get; private init; }

    /// <summary>
    ///     Gets a value indicating whether the problems that have a fix are fixed instead of only reported.
    /// </summary>
    public bool Fix { get; private init; }

    /// <summary>
    ///     Gets a value indicating whether a fix run only shows what it would change and writes no file.
    /// </summary>
    public bool DryRun { get; private init; }

    /// <summary>
    ///     Gets a value indicating whether a fix run also applies the unsafe fixes, which change how a value is
    ///     written or the order of keys.
    /// </summary>
    public bool UnsafeFixes { get; private init; }
    /// <summary>
    ///     Gets the proposed exit code for the application: 0 for success, 1 when an error was written or an
    ///     exit code of 1 was requested, and the highest code that was requested otherwise (2 for warnings
    ///     with <c>--strict</c>).
    /// </summary>
    public int ExitCode => Math.Max(_hasErrors ? 1 : 0, _requestedExitCode);

    /// <summary>
    ///     Private constructor - use Create factory method instead.
    /// </summary>
    private Context()
    {
    }

    /// <summary>
    ///     Creates a Context instance from command-line arguments.
    /// </summary>
    /// <param name="args">Command-line arguments.</param>
    /// <returns>A new Context instance.</returns>
    /// <exception cref="ArgumentException">Thrown when arguments are invalid.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the specified log file cannot be opened.</exception>
    public static Context Create(string[] args) => Create(args, Environment.GetEnvironmentVariable);

    /// <summary>
    ///     Creates a Context instance from command-line arguments and a source of environment variables.
    /// </summary>
    /// <param name="args">Command-line arguments.</param>
    /// <param name="getEnvironmentVariable">
    ///     Reads an environment variable by name, returning <see langword="null"/> when it is not set. The context
    ///     reads <c>GITHUB_ACTIONS</c> through it to choose the format for <c>auto</c>; tests pass their own
    ///     function instead of changing the environment of the process.
    /// </param>
    /// <returns>A new Context instance.</returns>
    /// <exception cref="ArgumentException">Thrown when arguments are invalid.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the specified log file cannot be opened.</exception>
    internal static Context Create(string[] args, Func<string, string?> getEnvironmentVariable)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(getEnvironmentVariable);

        var parser = new ArgumentParser();
        parser.ParseArguments(args);

        var result = new Context
        {
            Version = parser.Version,
            Help = parser.Help,
            Silent = parser.Silent,
            Validate = parser.Validate,
            ResultsFile = parser.ResultsFile,
            HeadingDepth = parser.HeadingDepth,
            Paths = [.. parser.Paths],
            ConfigFile = parser.ConfigFile,
            ConfigData = parser.ConfigData,
            Format = parser.Format ?? AutoFormat(getEnvironmentVariable),
            Strict = parser.Strict,
            NoWarnings = parser.NoWarnings,
            ListFiles = parser.ListFiles,
            Fix = parser.Fix,
            DryRun = parser.DryRun,
            UnsafeFixes = parser.UnsafeFixes
        };

        // Open log file if specified
        if (parser.LogFile != null)
        {
            result.OpenLogFile(parser.LogFile);
        }

        return result;
    }

    /// <summary>
    ///     Chooses the format for <c>auto</c>, which is also the default.
    /// </summary>
    /// <remarks>
    ///     The Python yamllint chooses <c>github</c> under GitHub Actions and the colored format on a terminal;
    ///     this tool has no colored format, so everything else is <c>standard</c>.
    /// </remarks>
    /// <param name="getEnvironmentVariable">Reads an environment variable by name.</param>
    /// <returns><see cref="OutputFormat.GitHub"/> when <c>GITHUB_ACTIONS</c> is <c>true</c>, else <see cref="OutputFormat.Standard"/>.</returns>
    private static OutputFormat AutoFormat(Func<string, string?> getEnvironmentVariable) =>
        string.Equals(getEnvironmentVariable("GITHUB_ACTIONS"), "true", StringComparison.OrdinalIgnoreCase)
            ? OutputFormat.GitHub
            : OutputFormat.Standard;

    /// <summary>
    ///     Opens the log file for writing
    /// </summary>
    /// <param name="logFile">Log file path</param>
    /// <remarks>
    ///     The folder of the log file is created when it does not exist.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when the folder cannot be created or the file cannot be opened.
    /// </exception>
    private void OpenLogFile(string logFile)
    {
        try
        {
            // Create the folder of the log file when it does not exist
            PathHelpers.CreateParentDirectory(logFile);

            // Open with AutoFlush enabled so log entries are immediately written to disk
            // even if the application terminates unexpectedly before Dispose is called
            UseLogStream(new FileStream(logFile, FileMode.Create, FileAccess.Write, FileShare.Read));
        }
        // Generic catch is justified here to wrap any file system exception with context.
        // Expected exceptions include IOException, UnauthorizedAccessException, ArgumentException,
        // NotSupportedException, and other file system-related exceptions.
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to open log file '{logFile}': {ex.Message}", ex);
        }
    }

    /// <summary>
    ///     Writes the log to a stream, with every entry flushed as it is written.
    /// </summary>
    /// <param name="stream">The writable stream; the context owns it and disposes it.</param>
    /// <remarks>
    ///     <see cref="OpenLogFile"/> passes the log file stream. Tests pass a failing stream to verify the
    ///     handling of log write failures.
    /// </remarks>
    internal void UseLogStream(Stream stream) =>
        _logWriter = new StreamWriter(stream) { AutoFlush = true };

    /// <summary>
    ///     Writes a line to the log file, if logging is enabled.
    /// </summary>
    /// <param name="message">The message to write.</param>
    /// <remarks>
    ///     A log that can no longer be written is dropped and reported once on stderr, and the run fails with
    ///     exit code 1, because the user relies on the log. The failure never escapes to the caller.
    /// </remarks>
    private void WriteToLog(string message)
    {
        if (_logWriter is null)
        {
            return;
        }

        try
        {
            _logWriter.WriteLine(message);
        }
        catch (Exception ex) when (IsLogFailure(ex))
        {
            var failedWriter = _logWriter;
            _logWriter = null;
            _hasErrors = true;
            DisposeQuietly(failedWriter);
            if (!Silent)
            {
                Console.Error.WriteLine($"Error: writing the log file failed, so the log is incomplete: {ex.Message}");
            }
        }
    }

    /// <summary>
    ///     Determines whether an exception is one that a log write or close can raise.
    /// </summary>
    /// <param name="ex">The exception.</param>
    /// <returns><see langword="true"/> for I/O, disposed-object, access, and encoding failures.</returns>
    private static bool IsLogFailure(Exception ex) =>
        ex is IOException or ObjectDisposedException or UnauthorizedAccessException or NotSupportedException
            or System.Text.EncoderFallbackException;

    /// <summary>
    ///     Disposes a log writer, ignoring the failures of the final flush.
    /// </summary>
    /// <param name="writer">The writer to dispose.</param>
    private static void DisposeQuietly(StreamWriter writer)
    {
        try
        {
            writer.Dispose();
        }
        catch (Exception ex) when (IsLogFailure(ex))
        {
            // Nothing more can be done for a log that already failed; the failure is reported by the caller
        }
    }

    /// <summary>
    ///     Helper class for parsing command-line arguments
    /// </summary>
    private sealed class ArgumentParser
    {
        /// <summary>
        ///     Gets a value indicating whether the version flag was specified.
        /// </summary>
        public bool Version { get; private set; }

        /// <summary>
        ///     Gets a value indicating whether the help flag was specified.
        /// </summary>
        public bool Help { get; private set; }

        /// <summary>
        ///     Gets a value indicating whether the silent flag was specified.
        /// </summary>
        public bool Silent { get; private set; }

        /// <summary>
        ///     Gets a value indicating whether the validate flag was specified.
        /// </summary>
        public bool Validate { get; private set; }

        /// <summary>
        ///     Gets the log file path.
        /// </summary>
        public string? LogFile { get; private set; }

        /// <summary>
        ///     Gets the validation results file path.
        /// </summary>
        public string? ResultsFile { get; private set; }

        /// <summary>
        ///     Gets the heading depth for markdown output.
        /// </summary>
        public int HeadingDepth { get; private set; } = 1;

        /// <summary>
        ///     Gets the files and directories to lint.
        /// </summary>
        public List<string> Paths { get; } = [];

        /// <summary>
        ///     Gets the configuration file path.
        /// </summary>
        public string? ConfigFile { get; private set; }

        /// <summary>
        ///     Gets the configuration data.
        /// </summary>
        public string? ConfigData { get; private set; }

        /// <summary>
        ///     Gets the output format, or <see langword="null"/> for <c>auto</c> (the default).
        /// </summary>
        public OutputFormat? Format { get; private set; }

        /// <summary>
        ///     Gets a value indicating whether the strict flag was specified.
        /// </summary>
        public bool Strict { get; private set; }

        /// <summary>
        ///     Gets a value indicating whether the no-warnings flag was specified.
        /// </summary>
        public bool NoWarnings { get; private set; }

        /// <summary>
        ///     Gets a value indicating whether the list-files flag was specified.
        /// </summary>
        public bool ListFiles { get; private set; }

        /// <summary>
        ///     Gets a value indicating whether the fix flag was specified.
        /// </summary>
        public bool Fix { get; private set; }

        /// <summary>
        ///     Gets a value indicating whether the dry-run flag was specified.
        /// </summary>
        public bool DryRun { get; private set; }

        /// <summary>
        ///     Gets a value indicating whether the unsafe-fixes flag was specified.
        /// </summary>
        public bool UnsafeFixes { get; private set; }
        /// <summary>
        ///     The recognized option tokens, none of which may be used as the value of an option that takes a
        ///     value. Must list every option handled by <see cref="ParseArgument"/>.
        /// </summary>
        private static readonly HashSet<string> KnownOptions = new(StringComparer.Ordinal)
        {
            "-v", "--version", "-?", "-h", "--help", "--silent", "--validate", "--log", "--results", "--result",
            "--depth", "--", "-c", "--config", "-d", "--config-data", "-f", "--format", "-s", "--strict",
            "--no-warnings", "--list-files", "--fix", "--dry-run", "--unsafe-fixes"
        };

        /// <summary>
        ///     Indicates whether <c>--</c> was seen, after which every argument is a path.
        /// </summary>
        private bool _endOfOptions;

        /// <summary>
        ///     Parses command-line arguments
        /// </summary>
        /// <param name="args">Command-line arguments.</param>
        /// <exception cref="ArgumentException">Thrown when an argument is invalid.</exception>
        public void ParseArguments(string[] args)
        {
            // Validate input
            ArgumentNullException.ThrowIfNull(args);

            int i = 0;
            while (i < args.Length)
            {
                var arg = args[i++];
                i = ParseArgument(arg, args, i);
            }

            // The two ways to give the configuration exclude each other
            if (ConfigFile != null && ConfigData != null)
            {
                throw new ArgumentException("--config and --config-data cannot be used together");
            }

            // A dry run is a way of fixing, and listing files is not linting at all
            if (DryRun && !Fix)
            {
                throw new ArgumentException("--dry-run can only be used together with --fix");
            }

            if (UnsafeFixes && !Fix)
            {
                throw new ArgumentException("--unsafe-fixes can only be used together with --fix");
            }

            if (Fix && ListFiles)
            {
                throw new ArgumentException("--fix and --list-files cannot be used together");
            }
        }

        /// <summary>
        ///     Parses a single argument
        /// </summary>
        /// <param name="arg">Argument to parse</param>
        /// <param name="args">All arguments</param>
        /// <param name="index">Current index</param>
        /// <returns>Updated index</returns>
        private int ParseArgument(string arg, string[] args, int index)
        {
            // After "--", and for every argument that is not an option, the argument is a path
            if (_endOfOptions || !arg.StartsWith('-'))
            {
                Paths.Add(arg);
                return index;
            }

            switch (arg)
            {
                case "-v":
                case "--version":
                    Version = true;
                    return index;

                case "-?":
                case "-h":
                case "--help":
                    Help = true;
                    return index;

                case "--silent":
                    Silent = true;
                    return index;

                case "--validate":
                    Validate = true;
                    return index;

                case "--log":
                    LogFile = GetRequiredStringArgument(arg, args, index, "a filename argument");
                    return index + 1;

                case "--results":
                case "--result":
                    ResultsFile = GetRequiredStringArgument(arg, args, index, "a results filename argument");
                    return index + 1;

                case "--depth":
                    HeadingDepth = GetRequiredIntArgument(arg, args, index, "a heading depth argument", 1, 6);
                    return index + 1;

                case "--":
                    _endOfOptions = true;
                    return index;

                case "-c":
                case "--config":
                    ConfigFile = GetRequiredStringArgument(arg, args, index, "a configuration filename argument");
                    return index + 1;

                case "-d":
                case "--config-data":
                    ConfigData = GetRequiredStringArgument(arg, args, index, "a preset name or YAML argument");
                    return index + 1;

                case "-f":
                case "--format":
                    Format = GetRequiredFormatArgument(arg, args, index);
                    return index + 1;

                case "-s":
                case "--strict":
                    Strict = true;
                    return index;

                case "--no-warnings":
                    NoWarnings = true;
                    return index;

                case "--list-files":
                    ListFiles = true;
                    return index;

                case "--fix":
                    Fix = true;
                    return index;

                case "--dry-run":
                    DryRun = true;
                    return index;

                case "--unsafe-fixes":
                    UnsafeFixes = true;
                    return index;

                default:
                    throw new ArgumentException($"Unsupported argument '{arg}'");
            }
        }

        /// <summary>
        ///     Gets a required string argument value
        /// </summary>
        /// <param name="arg">Argument name</param>
        /// <param name="args">All arguments</param>
        /// <param name="index">Current index</param>
        /// <param name="description">Description of what's required</param>
        /// <returns>Argument value</returns>
        private static string GetRequiredStringArgument(string arg, string[] args, int index, string description)
        {
            if (index >= args.Length)
            {
                throw new ArgumentException($"{arg} requires {description}");
            }

            // A recognized option in the value position means the value is missing; accepting it would silently
            // change what the command line does. A value that merely starts with '-' (such as YAML) is allowed.
            var value = args[index];
            if (KnownOptions.Contains(value))
            {
                throw new ArgumentException(
                    $"{arg} requires {description}, but the next argument is the option '{value}'");
            }

            return value;
        }

        /// <summary>
        ///     Gets the required output format argument value
        /// </summary>
        /// <param name="arg">Argument name</param>
        /// <param name="args">All arguments</param>
        /// <param name="index">Current index</param>
        /// <returns>The output format, or <see langword="null"/> for <c>auto</c></returns>
        private static OutputFormat? GetRequiredFormatArgument(string arg, string[] args, int index)
        {
            var value = GetRequiredStringArgument(arg, args, index, "a format argument");
            return value.ToLowerInvariant() switch
            {
                "auto" => null,
                "standard" => OutputFormat.Standard,
                "parsable" => OutputFormat.Parsable,
                "github" => OutputFormat.GitHub,
                "json" => OutputFormat.Json,
                _ => throw new ArgumentException(
                    $"{arg} requires one of auto, standard, parsable, github, or json, not '{value}'")
            };
        }

        /// <summary>
        ///     Gets a required integer argument value
        /// </summary>
        /// <param name="arg">Argument name</param>
        /// <param name="args">All arguments</param>
        /// <param name="index">Current index</param>
        /// <param name="description">Description of what's required</param>
        /// <param name="min">Minimum valid value (inclusive)</param>
        /// <param name="max">Maximum valid value (inclusive)</param>
        /// <returns>Argument value as an integer in [min, max]</returns>
        private static int GetRequiredIntArgument(string arg, string[] args, int index, string description, int min = 1, int max = int.MaxValue)
        {
            var value = GetRequiredStringArgument(arg, args, index, description);
            if (!int.TryParse(value, out var result) || result < min || result > max)
            {
                throw new ArgumentException($"{arg} requires an integer between {min} and {max} for {description}");
            }

            return result;
        }
    }

    /// <summary>
    ///     Writes a line of output to the console and log file (if logging is enabled).
    /// </summary>
    /// <param name="message">The message to write.</param>
    /// <remarks>
    ///     Output is written to stdout. When <see cref="Silent"/> is <c>true</c>, stdout output is
    ///     suppressed, but the message is still written to the log file when one is open.
    /// </remarks>
    public void WriteLine(string message)
    {
        // Write to console unless silent mode is enabled
        if (!Silent)
        {
            Console.WriteLine(message);
        }

        // Write to log file if logging is enabled
        WriteToLog(message);
    }

    /// <summary>
    ///     Writes an error message to the error console and log file (if logging is enabled).
    /// </summary>
    /// <param name="message">The error message to write.</param>
    /// <remarks>
    ///     <c>_hasErrors</c> is set to <c>true</c> unconditionally, so <see cref="ExitCode"/> will
    ///     return 1 regardless of whether <see cref="Silent"/> suppresses the console output.
    ///     Stderr output is suppressed when <see cref="Silent"/> is <c>true</c>, but the message
    ///     is still written to the log file when one is open.
    /// </remarks>
    public void WriteError(string message)
    {
        // Mark that we have encountered errors
        _hasErrors = true;

        // Write to error console unless silent mode is enabled
        if (!Silent)
        {
            var previousColor = Console.ForegroundColor;
            Console.ForegroundColor = ConsoleColor.Red;
            Console.Error.WriteLine(message);
            Console.ForegroundColor = previousColor;
        }

        // Write to log file if logging is enabled
        WriteToLog(message);
    }

    /// <summary>
    ///     Writes an informational note to the error console and log file (if logging is enabled).
    /// </summary>
    /// <param name="message">The note to write.</param>
    /// <remarks>
    ///     A note is not a failure: it does not change <see cref="ExitCode"/>. It goes to stderr so that
    ///     stdout carries only the report, and it is suppressed on the console when <see cref="Silent"/> is
    ///     <c>true</c> but still written to the log file.
    /// </remarks>
    public void WriteNote(string message)
    {
        // Write to error console unless silent mode is enabled
        if (!Silent)
        {
            Console.Error.WriteLine(message);
        }

        // Write to log file if logging is enabled
        WriteToLog(message);
    }

    /// <summary>
    ///     Requests an exit code for the application without reporting an error.
    /// </summary>
    /// <param name="exitCode">The exit code to request, 0, 1, or 2; the highest request wins.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="exitCode"/> is not 0, 1, or 2, the exit codes the tool documents.
    /// </exception>
    /// <remarks>
    ///     Used for the exit code 2 of warnings with <c>--strict</c>, which is not an error message but must
    ///     still fail the run. <see cref="ExitCode"/> is the larger of this request and the 1 that
    ///     <see cref="WriteError"/> implies.
    /// </remarks>
    public void RequestExitCode(int exitCode)
    {
        // Only the documented exit codes may leave the tool
        if (exitCode is < 0 or > 2)
        {
            throw new ArgumentOutOfRangeException(
                nameof(exitCode),
                exitCode,
                "The exit code must be 0, 1, or 2.");
        }

        _requestedExitCode = Math.Max(_requestedExitCode, exitCode);
    }

    /// <summary>
    ///     Disposes resources used by the Context.
    /// </summary>
    public void Dispose()
    {
        // Close and dispose the log file writer if it exists; a failure of the final flush is ignored
        if (_logWriter is not null)
        {
            DisposeQuietly(_logWriter);
            _logWriter = null;
        }
    }
}
