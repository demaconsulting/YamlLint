## Program

### Verification Approach

`Program` is verified with unit tests defined in `ProgramTests.cs`. Because `Program` directly
instantiates `Context` from real arguments and calls `Validation.Run` when needed, no mocking
is required. Tests pass controlled argument arrays and assert on captured console output and
exit codes.

### Test Environment

N/A - standard test environment.

### Acceptance Criteria

- All unit tests pass with zero failures.
- Exit code 0 is returned for clean runs and for warnings without `--strict`; exit code 1 for
  errors, failures, and invalid arguments; exit code 2 for warnings only with `--strict`.
- A lint or fix run prints no banner.
- Exit code 1 is returned when invalid arguments are supplied to `Program.Main`.
- `Program.Version` returns a non-empty, non-null string.
- `Program.Main` answers the `help` command before the options are parsed, and the usage
  information ends with the pointer to the help command.

### Test Scenarios

**Program_Run_WithVersionFlag_DisplaysVersionOnly**: `Program.Run` is called with a context
created from `["--version"]`; the output contains the version string, "Copyright" does not
appear, the banner prefix does not appear, and exit code is 0, confirming version-only output
with no banner. This scenario is tested by `Program_Run_WithVersionFlag_DisplaysVersionOnly`.

**Program_Run_WithHelpFlag_DisplaysUsageInformation**: `Program.Run` is called with a context
from `["--help"]`; the output contains "Usage:", "Options:", "--version", "--help", and the
`help [topic]` usage line, ends with the pointer to the help command, and exit code is 0. This
scenario is tested by `Program_Run_WithHelpFlag_DisplaysUsageInformation`.

**Program_Run_WithHelpFlag_NamesToolPackageAndInstallCommands**: `Program.Run` is called with a context from
`["--help"]`; the output has the banner line with the package `DemaConsulting.YamlLint.Tool`, the commands of the
local tool manifest and of the global install, and the notes that the library and Python's `yamllint` are different
programs. This scenario is tested by `Program_Run_WithHelpFlag_NamesToolPackageAndInstallCommands`.

**Program_Run_WithValidateFlag_RunsValidation**: `Program.Run` is called with a context from
`["--validate"]`; the output contains "Total Tests:" and exit code is 0, confirming the
self-validation suite is invoked and completes successfully. This scenario is tested by
`Program_Run_WithValidateFlag_RunsValidation`.

**Program_Run_NoArguments_LintsCurrentDirectoryWithoutBanner**: In a temporary working
directory with a configuration and a file with trailing spaces, `Program.Run` is called with an
empty argument array; the output reports the problem, contains neither the banner nor the
copyright notice, and exit code is 1. This scenario is tested by
`Program_Run_NoArguments_LintsCurrentDirectoryWithoutBanner`.

**Program_Run_NoArgumentsInCleanDirectory_PrintsNothingAndSucceeds**: In a temporary working
directory with only a clean file, `Program.Run` is called with an empty argument array; neither
stdout nor stderr receives output and exit code is 0. This scenario is tested by
`Program_Run_NoArgumentsInCleanDirectory_PrintsNothingAndSucceeds`.

**Program_Run_WithHelpFlag_ListsLintOptions**: `Program.Run` is called with a context from `["--help"]`; the output has
the banner, the `[options] [paths...]` usage line, every lint option (`--config`, `--config-data`, `--format`,
`--strict`, `--no-warnings`, `--list-files`, `--fix`, `--unsafe-fixes`, `--dry-run`), the `--results, --result <file>`
line that names the legacy alias, and the exit-code summary. This scenario is tested by
`Program_Run_WithHelpFlag_ListsLintOptions`.

**Program_RequestCancellation_CancelRequested_CancelsTokenAndKeepsProcessAlive**: The Ctrl+C handler
logic is called with a token source and a stand-in for `ConsoleCancelEventArgs.Cancel`; the stand-in
receives `true` and the token is canceled. This scenario is tested by
`Program_RequestCancellation_CancelRequested_CancelsTokenAndKeepsProcessAlive`.

**Program_RunWithCancellation_CanceledToken_ReportsCancellationAndExitsOne**: A run with a token
canceled through the handler logic reports on stderr that it was canceled and has exit code 1. The
subscription to `Console.CancelKeyPress` itself is not raised by a test, because a console event cannot be
raised portably; it is one line of `Program.Main` that passes the event arguments to the tested logic. This
scenario is tested by `Program_RunWithCancellation_CanceledToken_ReportsCancellationAndExitsOne`.

**Program_RequestCancellation_NullArguments_ThrowsArgumentNullException**: A null token source or a null
callback throws an `ArgumentNullException`. This scenario is tested by
`Program_RequestCancellation_NullArguments_ThrowsArgumentNullException`.

**Program_RunWithCancellation_CanceledFixRun_ReportsFixCancellationAndKeepsFile**: A `--fix` run with a token
canceled through the handler logic reports on stderr that the fix run was canceled, has exit code 1, and leaves
the file as it was. This scenario is tested by
`Program_RunWithCancellation_CanceledFixRun_ReportsFixCancellationAndKeepsFile`.

**Program_Main_FixFile_ReturnsFixExitCode**: `Program.Main` is invoked with `--fix` on a clean file (exit code 0,
file unchanged), with `--fix` on a file with a problem that a fix repairs (exit code 0, file holds the fixed text),
and with `--fix --dry-run` on that file (exit code 1, file unchanged). This scenario is tested by
`Program_Main_FixFile_ReturnsFixExitCode`.

**Program_Main_FixFileWithRemainingError_ReturnsOne**: `Program.Main` is invoked with `--fix` on a file with a
trailing space and a key too long to wrap; the exit code is 1 and the file has the trailing space removed. This
scenario is tested by `Program_Main_FixFileWithRemainingError_ReturnsOne`.

**Program_Main_LintFile_ReturnsLintExitCode**: `Program.Main` is invoked on a clean file, on a
file with an error, and on a file with only a warning with `--strict`; the exit codes are 0, 1,
and 2. This scenario is tested by `Program_Main_LintFile_ReturnsLintExitCode`.

**Program_Version_ReturnsNonEmptyString**: The `Program.Version` static property is read; the
returned string is non-empty and non-null, confirming the version is resolvable from the
assembly attributes. This scenario is tested by `Program_Version_ReturnsNonEmptyString`.

**Program_Main_WithInvalidArgs_ReturnsNonZeroExitCode**: `Program.Main` is invoked with
`["--invalid-argument"]`; the exit code is 1, confirming that invalid arguments are caught and
handled without re-throwing. This scenario is tested by
`Program_Main_WithInvalidArgs_ReturnsNonZeroExitCode`.

**Program_Run_WithShortVersionFlag_DisplaysVersion**: `Program.Run` is called with a context
from `["-v"]`; the output contains the version string and exit code is 0. This scenario is
tested by `Program_Run_WithShortVersionFlag_DisplaysVersion`.

**Program_Run_WithShortHelpFlag_DisplaysUsage**: `Program.Run` is called with a context from
`["-h"]`; the output contains "Usage:" and "Options:" and exit code is 0. This scenario is
tested by `Program_Run_WithShortHelpFlag_DisplaysUsage`.

**Program_Run_WithQuestionMarkFlag_DisplaysUsage**: `Program.Run` is called with a context from
`["-?"]`; the output contains "Usage:" and "Options:" and exit code is 0. This scenario is
tested by `Program_Run_WithQuestionMarkFlag_DisplaysUsage`.

**Program_Main_WithHelpVerb_PrintsHelpIndex**: `Program.Main` is invoked with `["help"]`, which
is not an option; the captured console output contains the help topic index and no banner, and
the exit code is 0, confirming the help command is answered before the options are parsed. This
scenario is tested by `Program_Main_WithHelpVerb_PrintsHelpIndex`.

**Program_Main_WithInvalidArgs_ReportsErrorWithoutParameterName**: `Main` is called with an unknown argument;
stderr is exactly `Error: Unsupported argument '--invalid-argument'`, without a `(Parameter 'args')` suffix, and
the exit code is 1. This scenario is tested by `Program_Main_WithInvalidArgs_ReportsErrorWithoutParameterName`.

**Program_Main_WithBlockedLogFolder_ReportsErrorAndReturnsOne**: `Main` is called with a log file below an
existing file; stderr is one `Error: Failed to open log file` line and the exit code is 1. This scenario is tested
by `Program_Main_WithBlockedLogFolder_ReportsErrorAndReturnsOne`.

**Program_Main_OutputFailsWithExpectedError_ReportsErrorAndReturnsOne**: For each expected failure type
(`IOException`, `UnauthorizedAccessException`, `FormatException`, `InvalidDataException`), standard output is
replaced by a writer that raises it, and `Main` runs `--version`; the failure travels through the run to `Main`,
stderr is exactly `Error: {message}`, and the exit code is 1. This scenario is tested by
`Program_Main_OutputFailsWithExpectedError_ReportsErrorAndReturnsOne`.

**Program_Main_OutputFailsWithUnexpectedError_ReportsUnexpectedErrorAndRethrows**: Standard output raises a
`NullReferenceException`; `Main` writes `Unexpected error: {message}` and re-throws it for the runtime. This
scenario is tested by `Program_Main_OutputFailsWithUnexpectedError_ReportsUnexpectedErrorAndRethrows`.

**Program_IsExpectedError_ExpectedFailure_ReturnsTrue**: The argument, operation, file-system (including
`IOException` subclasses), and data failure types are classed as expected errors. This scenario is tested by
`Program_IsExpectedError_ExpectedFailure_ReturnsTrue`.

**Program_IsExpectedError_UnexpectedFailure_ReturnsFalse**: A `NullReferenceException` is not classed as an
expected error. This scenario is tested by `Program_IsExpectedError_UnexpectedFailure_ReturnsFalse`.
