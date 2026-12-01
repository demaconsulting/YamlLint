## Cli

### Verification Approach

The `Cli` subsystem is verified by integration tests defined in `CliSubsystemTests.cs`. Each
test exercises `Context.Create` and `Program.Run` together (which includes `LintCommand` and
`ProblemFormatter` for lint runs), treating them as the observable subsystem interface. Tests
pass controlled argument arrays and assert on captured console output, file-system side-effects,
and exit codes. Lint scenarios run in a temporary working directory whose files are written from
C# strings. `Validation` (part of the `SelfTest` subsystem)
executes its real logic in scenarios that exercise the `--validate` path; no mocking is applied
at any level.

The help command is verified through `HelpCommand.Create`, which writes to in-memory writers.

### Test Environment

N/A - standard test environment.

### Acceptance Criteria

- All integration tests pass with zero failures.
- All supported flags produce the correct observable behavior when passed through `Context.Create`
  and `Program.Run`.
- Invalid arguments produce exit code 1 and an error message.
- Log files and results files are created at the specified paths when the corresponding flags
  are used.
- The `help` command prints a requested topic from the built-in help cards.
- A lint run reports problems in the selected format, exits with 0, 1, or 2 as documented, reports
  configuration errors and failed paths on stderr, and prints no banner.

### Test Scenarios

**CliSubsystem_VersionFlow_ContextAndProgram_DisplaysVersionAndExits**: Arguments `["--version"]`
are passed through `Context.Create` and `Program.Run`; standard output contains the version
string and exit code is 0. This scenario is tested by
`CliSubsystem_VersionFlow_ContextAndProgram_DisplaysVersionAndExits`.

**CliSubsystem_VersionFlow_ContextAndProgram_DisplaysVersionAndExits_WithShortVFlag**: Arguments
`["-v"]` are passed through `Context.Create` and `Program.Run`; standard output contains the
version string and exit code is 0. This scenario is tested by
`CliSubsystem_VersionFlow_ContextAndProgram_DisplaysVersionAndExits_WithShortVFlag`.

**CliSubsystem_HelpFlow_ContextAndProgram_DisplaysHelpAndExits**: Arguments `["--help"]` are
passed through `Context.Create` and `Program.Run`; standard output contains help text and exit
code is 0. This scenario is tested by
`CliSubsystem_HelpFlow_ContextAndProgram_DisplaysHelpAndExits`.

**CliSubsystem_HelpFlow_ContextAndProgram_DisplaysHelpAndExits_WithShortQuestionFlag**: Arguments
`["-?"]` are passed; standard output contains help text and exit code is 0. This scenario is
tested by
`CliSubsystem_HelpFlow_ContextAndProgram_DisplaysHelpAndExits_WithShortQuestionFlag`.

**CliSubsystem_HelpFlow_ContextAndProgram_DisplaysHelpAndExits_WithShortHFlag**: Arguments
`["-h"]` are passed; standard output contains help text and exit code is 0. This scenario is
tested by `CliSubsystem_HelpFlow_ContextAndProgram_DisplaysHelpAndExits_WithShortHFlag`.

**CliSubsystem_ValidateFlow_ContextAndProgram_RunsValidationAndExits**: Arguments `["--validate"]`
are passed; standard output contains `"Total Tests:"` and exit code is 0. This scenario is
tested by `CliSubsystem_ValidateFlow_ContextAndProgram_RunsValidationAndExits`.

**CliSubsystem_SilentFlow_ContextAndProgram_SuppressesOutput**: Arguments `["--version", "--silent"]`
are passed; standard output is empty and exit code is 0, confirming `--silent` suppresses all
console output. This scenario is tested by
`CliSubsystem_SilentFlow_ContextAndProgram_SuppressesOutput`.

**CliSubsystem_ResultsFlow_ContextAndProgram_WritesResultsFile**: Arguments
`["--validate", "--results", "<tmp>.trx"]` are passed; a results file is created at the
specified path and exit code is 0. This scenario is tested by
`CliSubsystem_ResultsFlow_ContextAndProgram_WritesResultsFile`.

**CliSubsystem_LogFlow_ContextAndProgram_WritesLogFile**: Arguments `["--log", "<tmp>.log"]` are
passed; a log file is created at the specified path and exit code is 0. This scenario is tested
by `CliSubsystem_LogFlow_ContextAndProgram_WritesLogFile`.

**CliSubsystem_InvalidArgs_ContextAndProgram_RejectsUnknownArgumentsAndExitsNonZero**: Arguments
`["--unknown-flag"]` are passed directly to `Program.Main`; exit code is 1 and standard error
contains an error message including the unknown flag. This scenario is tested by
`CliSubsystem_InvalidArgs_ContextAndProgram_RejectsUnknownArgumentsAndExitsNonZero`.

**CliSubsystem_ErrorOutput_ContextAndProgram_WritesErrorToStderr**: A `Context` is created with
no arguments and `WriteError` is called with a known message; standard error receives the
message and exit code is non-zero. This scenario is tested by
`CliSubsystem_ErrorOutput_ContextAndProgram_WritesErrorToStderr`.

**CliSubsystem_ResultAliasFlow_ContextAndProgram_WritesResultsFile**: Arguments
`["--validate", "--result", "<tmp>.trx"]` (legacy alias) are passed; a results file is created
at the specified path and exit code is 0. This scenario is tested by
`CliSubsystem_ResultAliasFlow_ContextAndProgram_WritesResultsFile`.

**CliSubsystem_DepthFlow_ContextAndProgram_AdjustsHeadingDepth**: Arguments `["--depth", "2"]`
are passed; the heading depth is set to 2 and exit code is 0, confirming the `--depth` flag is
correctly parsed and propagated through `Context`. This scenario is tested by
`CliSubsystem_DepthFlow_ContextAndProgram_AdjustsHeadingDepth`.

**CliSubsystem_HelpCommand_TopicRequested_PrintsTopic**: Arguments `["help", "command-line"]` are
offered to `HelpCommand.TryRun`, which answers with the command-line topic and exit code 0. This
scenario is tested by `CliSubsystem_HelpCommand_TopicRequested_PrintsTopic`.

**CliSubsystem_LintFlow_PathsGiven_ReportsProblemsOfThosePathsOnly**: Two folders with bad files
are present and only one is given as an argument; only that folder's problems are reported and the
exit code is 1. This scenario is tested by
`CliSubsystem_LintFlow_PathsGiven_ReportsProblemsOfThosePathsOnly`.

**CliSubsystem_ConfigFlow_ConfigDataOption_OverridesDiscoveredFile**: A discovered configuration
reports a problem and `--config-data` that disables the rule does not; the exit codes are 1 and 0.
This scenario is tested by `CliSubsystem_ConfigFlow_ConfigDataOption_OverridesDiscoveredFile`.

**CliSubsystem_ConfigFlow_InvalidConfiguration_ReportsPositionedErrorAndExitsOne**: `--config`
names a file with an unknown rule on line 3; stderr has `bad.yamllint(3,3): error: unknown rule`
and the exit code is 1. This scenario is tested by
`CliSubsystem_ConfigFlow_InvalidConfiguration_ReportsPositionedErrorAndExitsOne`.

**CliSubsystem_FormatFlow_EachFormat_ReportsSameProblem**: The same problem is reported with each
of the four formats, and each output has the shape of its format. This scenario is tested by
`CliSubsystem_FormatFlow_EachFormat_ReportsSameProblem`.

**CliSubsystem_ExitCodeFlow_StrictWarnings_ExitsTwoUnlessHidden**: A file with only a warning
gives exit code 0, with `--strict` exit code 2, and with `--strict --no-warnings` exit code 0. This
scenario is tested by `CliSubsystem_ExitCodeFlow_StrictWarnings_ExitsTwoUnlessHidden`.

**CliSubsystem_ListFilesFlow_ListsSelectedFilesWithoutLinting**: `--list-files` prints the
selected files and not their problems, with exit code 0. This scenario is tested by
`CliSubsystem_ListFilesFlow_ListsSelectedFilesWithoutLinting`.

**CliSubsystem_HintFlow_StandardReport_PointsToRuleHelp**: The standard report of a long line
contains `Rule help: yamllint help line-length`. This scenario is tested by
`CliSubsystem_HintFlow_StandardReport_PointsToRuleHelp`.

**CliSubsystem_FailureFlow_MissingPath_ReportsFailureAndLintsOtherPaths**: A missing path is
reported on stderr, the other path is still linted, and the exit code is 1. This scenario is
tested by `CliSubsystem_FailureFlow_MissingPath_ReportsFailureAndLintsOtherPaths`.
