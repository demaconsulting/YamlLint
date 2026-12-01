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
- A lint run prints no banner.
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

**Program_Run_WithHelpFlag_ListsLintOptions**: `Program.Run` is called with a context from
`["--help"]`; the output has the banner, the `[options] [paths...]` usage line, every lint option
(`--config`, `--config-data`, `--format`, `--strict`, `--no-warnings`, `--list-files`), and the
exit-code summary. This scenario is tested by `Program_Run_WithHelpFlag_ListsLintOptions`.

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
