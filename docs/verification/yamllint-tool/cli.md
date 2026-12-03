## Cli

### Verification Approach

The `Cli` subsystem is verified by integration tests defined in `CliSubsystemTests.cs`. Each
test exercises `Context.Create` and `Program.Run` together (which includes `LintCommand`, `FixCommand`, and
`ProblemFormatter` for lint and fix runs), treating them as the observable subsystem interface. Tests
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
- A fix run fixes the files that have fixable problems and writes only the files that changed, reports the
  problems that remain in the selected format, exits as a lint run does for the remaining problems, changes
  no file with `--dry-run` and exits with 1 when a file would change, and leaves a file with a syntax error alone.
  It applies the fixes that rewrite a value or sort keys only with `--unsafe-fixes`, never fixes a repeated key, and
  states in the JSON report for each problem whether it is fixable or fixable only with `--unsafe-fixes`.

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

**CliSubsystem_HelpCommand_NoTopic_PrintsIndexOfAllRootTopics**: The arguments `["help"]` print the
index with the `yamllint help <topic>` command of every root topic, including `fixing`, nothing on
stderr, and exit code 0. This scenario is tested by
`CliSubsystem_HelpCommand_NoTopic_PrintsIndexOfAllRootTopics`.

**CliSubsystem_HelpCommand_UnknownTopic_ExitsTwoWithSuggestion**: The arguments `["help", <topic>]`,
where the topic is `fixing` with one extra letter, answer with exit code 2 and a "Did you mean"
suggestion that names `fixing`. This scenario is tested by
`CliSubsystem_HelpCommand_UnknownTopic_ExitsTwoWithSuggestion`.

**CliSubsystem_HelpCommand_TopicAlias_PrintsTheAliasedTopic**: The arguments `["help", "format"]` print
the output formats topic, which starts with its title, with exit code 0. This scenario is tested by
`CliSubsystem_HelpCommand_TopicAlias_PrintsTheAliasedTopic`.

**CliSubsystem_HelpCommand_FixingTopic_PrintsTopicChildAndExample**: The `fixing` topic, its child
topic `fixing/rules`, and an example of the topic through `--example` are each printed with exit code 0
and non-empty output; the topic starts with its title. This scenario is tested by
`CliSubsystem_HelpCommand_FixingTopic_PrintsTopicChildAndExample`.

**CliSubsystem_LintFlow_PathsGiven_ReportsProblemsOfThosePathsOnly**: Two folders with bad files
are present and only one is given as an argument; only that folder's problems are reported and the
exit code is 1. This scenario is tested by
`CliSubsystem_LintFlow_PathsGiven_ReportsProblemsOfThosePathsOnly`.

**CliSubsystem_LintFlow_FileGiven_ReportsProblemsOfThatFileOnly**: Two bad files are present and only
one is given as an argument; only that file's problem is reported. This scenario is tested by
`CliSubsystem_LintFlow_FileGiven_ReportsProblemsOfThatFileOnly`.

**CliSubsystem_LintFlow_NoPaths_ReportsProblemsOfCurrentDirectory**: Without an argument, bad files
in the current directory and in a subdirectory are both reported. This scenario is tested by
`CliSubsystem_LintFlow_NoPaths_ReportsProblemsOfCurrentDirectory`.

**CliSubsystem_ConfigFlow_ConfigDataOption_OverridesDiscoveredFile**: A discovered configuration
reports a problem and `--config-data` that disables the rule does not; the exit codes are 1 and 0.
This scenario is tested by `CliSubsystem_ConfigFlow_ConfigDataOption_OverridesDiscoveredFile`.

**CliSubsystem_ConfigFlow_ConfigFileOption_OverridesDiscoveredFile**: The same, with `--config` that
names a file which disables the rule. This scenario is tested by
`CliSubsystem_ConfigFlow_ConfigFileOption_OverridesDiscoveredFile`.

**CliSubsystem_ConfigFlow_NoConfiguration_UsesDefaultSettings**: Without any configuration the default
settings report trailing spaces. This scenario is tested by
`CliSubsystem_ConfigFlow_NoConfiguration_UsesDefaultSettings`.

**CliSubsystem_ConfigFlow_ConfigFileAndConfigData_AreRejectedTogether**: `--config` and `--config-data`
given together, in either order, are a usage error with exit code 1 and nothing is linted. This scenario
is tested by `CliSubsystem_ConfigFlow_ConfigFileAndConfigData_AreRejectedTogether`.

**CliSubsystem_ConfigFlow_InvalidConfiguration_ReportsPositionedErrorAndExitsOne**: `--config`
names a file with an unknown rule on line 3; stderr has `bad.yamllint(3,3): error: unknown rule`
and the exit code is 1. This scenario is tested by
`CliSubsystem_ConfigFlow_InvalidConfiguration_ReportsPositionedErrorAndExitsOne`.

**CliSubsystem_FormatFlow_TextFormat_ReportsProblemWithExactContract**: The same problem is reported
with the standard, parsable, and GitHub formats, and the whole output of each is compared with the
documented contract. This scenario is tested by
`CliSubsystem_FormatFlow_TextFormat_ReportsProblemWithExactContract`.

**CliSubsystem_FormatFlow_JsonFormat_ReportsCompleteObject**: The JSON output parses as one object and
every documented member (`tool`, `version`, `summary`, `problems`, `failures`, `help`) has its documented
value. This scenario is tested by `CliSubsystem_FormatFlow_JsonFormat_ReportsCompleteObject`.

**CliSubsystem_FormatFlow_SpecialCharactersInFileName_AreEscapedOrRoundTripped**: A file name with `%`
and `,` is percent-escaped in the GitHub format and survives unchanged in the JSON format. This scenario
is tested by `CliSubsystem_FormatFlow_SpecialCharactersInFileName_AreEscapedOrRoundTripped`.

**CliSubsystem_ExitCodeFlow_StrictWarnings_ExitsTwoUnlessHidden**: A file with only a warning
gives exit code 0, with `--strict` exit code 2, and with `--strict --no-warnings` exit code 0; the
warning is in the report of the first two runs and absent from the third. This scenario is tested by
`CliSubsystem_ExitCodeFlow_StrictWarnings_ExitsTwoUnlessHidden`.

**CliSubsystem_ExitCodeFlow_CleanRun_ExitsZero**,
**CliSubsystem_ExitCodeFlow_ErrorProblem_ExitsOne**, and
**CliSubsystem_ExitCodeFlow_FileFailure_ExitsOne**: A clean file exits with 0 (also with `--strict`)
without output; an error-level problem exits with 1 (also with `--strict`); a missing path exits with 1
although no problem was found. These scenarios are tested by the tests of the same names.

**CliSubsystem_ListFilesFlow_ListsSelectedFilesWithoutLinting**: `--list-files` prints the
selected files and not their problems, with exit code 0. This scenario is tested by
`CliSubsystem_ListFilesFlow_ListsSelectedFilesWithoutLinting`.

**CliSubsystem_HintFlow_StandardReport_PointsToRuleHelp**: The standard report of a long line
contains `Rule help: yamllint help line-length`. This scenario is tested by
`CliSubsystem_HintFlow_StandardReport_PointsToRuleHelp`.

**CliSubsystem_FailureFlow_MissingPath_ReportsFailureAndLintsOtherPaths**: A missing path is
reported on stderr, the other path is still linted, and the exit code is 1. This scenario is
tested by `CliSubsystem_FailureFlow_MissingPath_ReportsFailureAndLintsOtherPaths`.

**CliSubsystem_NoFilesFlow_EmptyDirectory_WritesNoteAndExitsZero**: A directory without YAML files
gives an empty stdout, the note "No YAML files were found" on stderr, and exit code 0. This scenario is
tested by `CliSubsystem_NoFilesFlow_EmptyDirectory_WritesNoteAndExitsZero`.

**CliSubsystem_CancellationFlow_CanceledToken_ReportsFailureAndExitsOne**: The program runs with a
token that is already canceled; stderr says that the run was canceled and the exit code is 1. This
scenario is tested by `CliSubsystem_CancellationFlow_CanceledToken_ReportsFailureAndExitsOne`.

**CliSubsystem_InvalidArgs_OptionInPlaceOfValue_ExitsOne**: `--results --validate --silent` is passed
to `Program.Main`; the exit code is 1, stderr says that `--results` requires a value, and validation did
not run. This scenario is tested by `CliSubsystem_InvalidArgs_OptionInPlaceOfValue_ExitsOne`.

**CliSubsystem_LogFlow_LogWriteFails_FailsRunWithoutException**: A context whose log stream fails is
run on `--version`; no exception escapes, the version is still shown, and the exit code is 1. This
scenario is tested by `CliSubsystem_LogFlow_LogWriteFails_FailsRunWithoutException`.

**CliSubsystem_FixFlow_FileWithProblem_FixesFileAndLintsCleanAfterwards**: A file with trailing spaces is
linted (exit code 1), fixed with `--fix` (exit code 0, the line `a.yaml: fixed 1 problem (trailing-spaces 1)` and
the total `Fixed 1 problem in 1 file.`, the file holds the fixed text), and linted again (exit code 0). This
scenario is tested by `CliSubsystem_FixFlow_FileWithProblem_FixesFileAndLintsCleanAfterwards`.

**CliSubsystem_FixFlow_DryRun_ShowsDiffLeavesFileAndExitsOne**: `--fix --dry-run` prints `would fix` and the
unified diff, leaves the file as it was, and exits with 1. This scenario is tested by
`CliSubsystem_FixFlow_DryRun_ShowsDiffLeavesFileAndExitsOne`.

**CliSubsystem_FixFlow_JsonFormat_ReportsFixAndProblemsInOneObject**: `--fix -f json` on a file with a fixable
problem and a long key that no fix wraps prints one object with the `summary`, the `fix` object (one applied fix), and
the remaining problem with `fixable` false; the exit code is 1. This scenario is tested by
`CliSubsystem_FixFlow_JsonFormat_ReportsFixAndProblemsInOneObject`.

**CliSubsystem_FixFlow_Configuration_LimitsTheFix**: A configuration disables one rule and ignores one file; a
directive exempts one line. Only the problem that the configuration enables and the directive allows is fixed,
and the ignored file is not touched. This scenario is tested by
`CliSubsystem_FixFlow_Configuration_LimitsTheFix`.

**CliSubsystem_FixFlow_SyntaxError_LeavesFileAndExitsOne**: A file with an unclosed flow sequence and a
trailing space is not changed; the `syntax` problem is reported and the exit code is 1. This scenario is tested
by `CliSubsystem_FixFlow_SyntaxError_LeavesFileAndExitsOne`.

**CliSubsystem_FixFlow_MissingPath_ReportsFailureAndFixesOtherPaths**: A missing path is reported on stderr,
the other file is fixed, and the exit code is 1. This scenario is tested by
`CliSubsystem_FixFlow_MissingPath_ReportsFailureAndFixesOtherPaths`.

**CliSubsystem_FixFlow_RefusedFix_ReportsNoteAndKeepsExitCode**: A forbidden document start marker between two
documents cannot be removed without changing the data; stderr has the note with the position and the rule, the
warning remains in the report, the file is as it was, and the exit code is 0. This scenario is tested by
`CliSubsystem_FixFlow_RefusedFix_ReportsNoteAndKeepsExitCode`.

**CliSubsystem_FixFlow_RemainingWarnings_ExitCodeFollowsStrictAndNoWarnings**: After a fix, a remaining warning
gives exit code 0, with `--strict` exit code 2, and with `--strict --no-warnings` exit code 0, the warning being
absent from the third report. This scenario is tested by
`CliSubsystem_FixFlow_RemainingWarnings_ExitCodeFollowsStrictAndNoWarnings`.

**CliSubsystem_CancellationFlow_CanceledFixRun_ReportsFailureAndExitsOne**: The program runs `--fix` with a token
that is already canceled; stderr says that the run was canceled, the exit code is 1, and the file is as it was.
This scenario is tested by `CliSubsystem_CancellationFlow_CanceledFixRun_ReportsFailureAndExitsOne`.

**CliSubsystem_InvalidArgs_FixOptionMisuse_ReportsErrorAndExitsOne**: `--dry-run` without `--fix`, and `--fix`
with `--list-files`, are usage errors with the exit code 1 and the message that names both options; nothing is
printed on stdout and no file is changed. This scenario is tested by
`CliSubsystem_InvalidArgs_FixOptionMisuse_ReportsErrorAndExitsOne`.

The options `--unsafe-fixes` (its parsing, its use without `--fix` as a usage error, and its effect on a fix run, a dry
run, and the reports) are verified at the unit level by `Context_Create_FixAndUnsafeFixesFlags_SetsBoth`,
`Context_Create_FixDryRunAndUnsafeFixes_ParsesAllOfThem`,
`Context_Create_UnsafeFixesWithoutFix_ThrowsArgumentException`,
`FixCommand_RunAsync_UnsafeFixes_AreAppliedOnlyWithTheOption`,
`FixCommand_RunAsync_UnsafeProblemsWithoutUnsafeFixes_LeavesFileAndReportsHowToFixThem`,
`FixCommand_RunAsync_RepeatedKey_IsNeverFixedAndExitsOne`, and
`FixCommand_RunAsync_JsonFormatUnsafeProblem_ReportsUnsafeFixable`, which run the real `Context`, `FixCommand`, and
`ProblemFormatter` with the library.
