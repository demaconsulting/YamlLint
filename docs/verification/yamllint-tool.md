# YamlLintTool

## Verification Approach

System-level verification uses end-to-end integration tests that invoke the tool as a real
process via the `Runner.Run` helper in `IntegrationTests.cs`. Each test exercises the full
stack — argument parsing, dispatch, execution, and output — and validates both exit code and
combined console output. The tests treat the tool as a black box and assert only on observable
outputs; no internal implementation details are assumed.

`Runner.Run` merges stdout and stderr into a single combined output string. Per-stream assertions
(e.g., "standard error is empty") are not possible at that level; those assertions are made by
the scenarios that run `Program.Main` in this process with redirected console writers.

The help examples are verified with the example runner of HelpCards. It saves the source
examples of each help card to a fresh scratch folder and calls a delegate for each command
example; the delegate runs the built tool in that folder with `Runner.RunInDirectory`, and the
runner compares the exit code and the output with the `exit` and `expect` values of the example.
Before each command the delegate writes the files that the runner cannot save (a file without a
final line feed) and, when the folder has no configuration file, a `.yamllint.yaml` with
`extends: default`, so that a stray configuration file in a parent folder cannot change a result.

## Test Environment

Integration tests run on .NET 10.0 across Windows, Linux, and macOS. All scenarios are expected to produce identical
results on all supported platforms. Temporary files and directories are created and cleaned up within each test.

## Acceptance Criteria

- All integration tests pass with zero failures across all supported runtimes and platforms.
- Exit code 0 is returned for clean runs and for warnings without `--strict`; non-zero for all
  invalid argument combinations, errors, and failures; 2 for warnings only with `--strict`.
- A lint run prints no banner, and each output format has the documented shape.
- Results files are created at the specified paths when `--results` is used with `--validate`.
- Silent mode (`--silent`) produces empty combined output, also for a lint run with problems and
  failures; `--log` receives the same report and failures.
- Failures (missing or unreadable paths) exit with code 1 and do not stop the other files; a
  directory without YAML files exits with code 0 and a note; a canceled run exits with code 1.
- The `help` command lists the topics with exit code 0, and exits with code 2 for an unknown
  topic.
- Every command example in the help cards gives the exit code and output that its card states.
- A fix run rewrites the files that have fixable problems and only those, reports the changed files and the total,
  reports the problems that remain with the exit code of a lint run, never changes a file with a syntax error,
  reports a refused fix without changing the exit code, and, with `--dry-run`, writes nothing, shows the diff,
  and exits with at least 1 when a file would change. A plain `--fix` changes formatting only: the fixes that rewrite a
  value or sort keys need `--unsafe-fixes`, and a repeated key is never fixed. The JSON report states `fixable` and
  `unsafeFixable` for each problem and has
  the `fix` object for a fix run. A canceled fix run exits with code 1.
- The usage text lists the fix options (`--fix`, `--unsafe-fixes`, and `--dry-run`), the `fixing` help topic explains
  them and `--unsafe-fixes`, and the card of each rule states whether `--fix` fixes it, only `--fix --unsafe-fixes`
  does, or no fix exists.
- On each supported platform and runtime, the six self-validation tests (version display, help
  display, lint detects problems, lint accepts a clean file, lint honors a configuration, fix repairs problems)
  pass; this is
  the acceptance criterion of the platform requirements.

## Test Scenarios

**YamlLintTool_VersionFlag_Provided_OutputsVersion**: The `--version` flag is passed as
the sole argument; the tool outputs the version string and exits with code 0. This scenario is
tested by `YamlLintTool_VersionFlag_Provided_OutputsVersion`.

**YamlLintTool_HelpFlag_Provided_OutputsUsageInformation**: The `--help` flag is passed
as the sole argument; the combined output contains "Usage" and "Options" and the tool exits
with code 0. This scenario is tested by
`YamlLintTool_HelpFlag_Provided_OutputsUsageInformation`.

**YamlLintTool_ValidateFlag_Provided_RunsValidation**: The `--validate` flag is passed as
the sole argument; the combined output contains "Total Tests:" and the tool exits with code 0,
confirming the self-validation suite runs and completes successfully. This scenario is tested by
`YamlLintTool_ValidateFlag_Provided_RunsValidation`.

**YamlLintTool_ValidateFlag_Provided_RunsLintSelfTests**: The `--validate` flag is passed as the
sole argument; the combined output reports `YamlLintTool_LintDetectsProblems`,
`YamlLintTool_LintAcceptsCleanFile`, `YamlLintTool_LintHonorsConfiguration`, and
`YamlLintTool_FixRepairsProblems` as passed, shows `Total Tests: 6`, `Passed: 6`, and
`Failed: 0`, and the tool exits with code 0. This scenario is tested by
`YamlLintTool_ValidateFlag_Provided_RunsLintSelfTests`.

**YamlLintTool_ValidateWithTrxResults_Requested_GeneratesTrxFile**: The `--validate` flag
is combined with `--results <path>.trx`; a TRX file is created at the specified path, parses as XML
with a `TestRun` root, and holds a `Passed` result for each of the six self-tests; the tool exits with
code 0. This scenario is tested by `YamlLintTool_ValidateWithTrxResults_Requested_GeneratesTrxFile`.

**YamlLintTool_ValidateWithXmlResults_Requested_GeneratesJUnitFile**: The `--validate` flag
is combined with `--results <path>.xml`; a JUnit XML file is created at the specified path, parses as
XML with a `testsuites` root, and holds a test case without failure for each of the six self-tests; the
tool exits with code 0. This scenario is tested by
`YamlLintTool_ValidateWithXmlResults_Requested_GeneratesJUnitFile`.

**YamlLintTool_SilentFlag_Provided_SuppressesOutput**: The `--version` and `--silent`
flags are passed together; the combined output is empty or whitespace-only while the tool exits
with code 0, confirming silent mode suppresses all console output. This scenario is tested by
`YamlLintTool_SilentFlag_Provided_SuppressesOutput`.

**YamlLintTool_LogFlag_Provided_WritesOutputToFile**: The `--log <path>` flag is passed
pointing to a temporary file; the tool exits with code 0 and the log file is created containing
output that also appears in the combined console output. This scenario is tested by
`YamlLintTool_LogFlag_Provided_WritesOutputToFile`.

**YamlLintTool_UnknownArgument_Provided_ReturnsError**: An unrecognized argument
(`--unknown`) is passed; the tool exits with a non-zero code and the combined output contains
an error message identifying the unknown argument. This scenario is tested by
`YamlLintTool_UnknownArgument_Provided_ReturnsError`.

**YamlLintTool_ValidateWithDepth_DepthThree_OutputsCorrectHeadingLevel**: The `--validate`
flag is combined with `--depth 3`; every Markdown heading line of the output is exactly
`### DEMA Consulting YamlLint Tool` (level 3, and no heading of another level) and the tool exits with
code 0. This scenario is tested by `YamlLintTool_ValidateWithDepth_DepthThree_OutputsCorrectHeadingLevel`.

**YamlLintTool_NoArguments_Invoked_LintsWithoutBanner**: The tool is invoked as a process
without arguments in a temporary directory with a configuration and a file with trailing spaces;
the combined output reports the problem, contains neither the banner nor the copyright notice,
and the exit code is 1. This scenario is tested by
`YamlLintTool_NoArguments_Invoked_LintsWithoutBanner`.

The following scenarios run `Program.Main` in this process, in a temporary working directory
that holds the files of the scenario, and read the console output through redirected writers; the
files are written from C# strings, so no deliberately bad YAML is checked in.

**YamlLintTool_LintFile_WithProblem_ReportsAndExitsOne**: A file with trailing spaces is linted;
the output has the file, position, message, and rule, and the exit code is 1. This scenario is
tested by `YamlLintTool_LintFile_WithProblem_ReportsAndExitsOne`.

**YamlLintTool_LintFile_Clean_ExitsZero**: A clean file is linted; the output is empty and the
exit code is 0. This scenario is tested by `YamlLintTool_LintFile_Clean_ExitsZero`.

**YamlLintTool_LintDirectory_NoArguments_UsesCurrentDirectoryAndDiscoveredConfig**: The tool runs
without arguments in a directory whose configuration ignores one of two bad folders; only the
other is reported. This scenario is tested by
`YamlLintTool_LintDirectory_NoArguments_UsesCurrentDirectoryAndDiscoveredConfig`.

**YamlLintTool_ConfigData_Provided_OverridesDiscoveredConfig**: `--config-data` disables the rule
that the discovered configuration enables; the exit code is 0. This scenario is tested by
`YamlLintTool_ConfigData_Provided_OverridesDiscoveredConfig`.

**YamlLintTool_ConfigFile_Provided_OverridesDiscoveredConfig**: `--config <file>` disables the rule
that the discovered configuration enables; the run without the option exits with 1 and the run with it
exits with 0. This scenario is tested by `YamlLintTool_ConfigFile_Provided_OverridesDiscoveredConfig`.

**YamlLintTool_ConfigDefaults_NoConfiguration_UsesDefaultSettings**: A file with trailing spaces is
linted where no configuration exists; the default settings report the problem. This scenario is
tested by `YamlLintTool_ConfigDefaults_NoConfiguration_UsesDefaultSettings`.

**YamlLintTool_ConfigConflict_ConfigAndConfigData_ReportsErrorAndExitsOne**: `--config` and
`--config-data` are given together; stderr says that they cannot be used together, nothing is linted, and
the exit code is 1. This scenario is tested by
`YamlLintTool_ConfigConflict_ConfigAndConfigData_ReportsErrorAndExitsOne`.

**YamlLintTool_OptionValue_OptionInPlaceOfValue_ReportsErrorAndExitsOne**: `-f --strict a.yaml` puts an
option where the format belongs; stderr names `--strict`, nothing is linted, and the exit code is 1. This
scenario is tested by `YamlLintTool_OptionValue_OptionInPlaceOfValue_ReportsErrorAndExitsOne`.

**YamlLintTool_LintFailures_MissingPath_ReportsFailureAndLintsOtherPaths** and
**YamlLintTool_LintFailures_UnreadableFile_ReportsFailureAndLintsOtherFiles**: A missing path, and a file
that is not valid UTF-8, are each given before a file with a problem; stderr names the failed path, the
problem of the other file is reported on stdout, and the exit code is 1. These scenarios are tested by
the tests of the same names.

**YamlLintTool_LintNoFiles_EmptyDirectory_WritesNoteAndExitsZero**: The tool runs in a directory
without YAML files; stdout is empty, stderr has the note that no YAML files were found, and the exit code
is 0. This scenario is tested by `YamlLintTool_LintNoFiles_EmptyDirectory_WritesNoteAndExitsZero`.

**YamlLintTool_LintCancellation_CanceledRun_ReportsFailureAndExitsOne**: The cancellation request that
Ctrl+C makes is raised through the program's own handler logic (`Program.RequestCancellation`), and the
program is run in this process with the canceled token; the handler keeps the process alive, stderr says
that the run was canceled, and the exit code is 1. A console cannot be sent Ctrl+C portably across the
supported platforms, so this scenario does not start a process; the subscription to `Console.CancelKeyPress`
is a single line of `Program.Main` that calls the tested logic. This scenario is tested by
`YamlLintTool_LintCancellation_CanceledRun_ReportsFailureAndExitsOne`.

**YamlLintTool_SilentFlag_LintRun_SuppressesReportAndErrors**: As a process, `--silent` is combined with
a file with a problem and a missing path; the combined output is empty and the exit code is 1. This
scenario is tested by `YamlLintTool_SilentFlag_LintRun_SuppressesReportAndErrors`.

**YamlLintTool_LogFlag_LintRun_WritesReportAndErrorsToFile**: As a process, `--log <file>` is combined
with a file with a problem and a missing path; the console and the log file both hold the report and the
failure, and the exit code is 1. This scenario is tested by
`YamlLintTool_LogFlag_LintRun_WritesReportAndErrorsToFile`.

**YamlLintTool_ValidateWithUnwritableResults_FolderIsFile_ReturnsNonZero**: `--validate` is combined with a
results path whose folder is an existing file, so the folder cannot be created; the output reports
`Error: Failed to write results file` once, no file exists, and the exit code is 1. This scenario is tested by
`YamlLintTool_ValidateWithUnwritableResults_FolderIsFile_ReturnsNonZero`.

**YamlLintTool_ValidateWithResults_DirectoryMissing_CreatesFolderAndWritesFile**: `--validate` is combined with
a results path two levels below a folder that does not exist; the folder is created, the results file is
written, and the exit code is 0. This scenario is tested by
`YamlLintTool_ValidateWithResults_DirectoryMissing_CreatesFolderAndWritesFile`.

**YamlLintTool_LogFlag_MissingFolder_CreatesFolderAndWritesLog**: `--version` is combined with a log path two
levels below a folder that does not exist; the folder is created, the log holds the output, and the exit code
is 0. This scenario is tested by `YamlLintTool_LogFlag_MissingFolder_CreatesFolderAndWritesLog`.

**YamlLintTool_LogFlag_FolderIsFile_ReportsErrorAndExitsOne**: `--log` names a path whose folder is an existing
file; the output is one `Error: Failed to open log file` line without a stack trace, and the exit code is 1.
This scenario is tested by `YamlLintTool_LogFlag_FolderIsFile_ReportsErrorAndExitsOne`.

**YamlLintTool_Validate_Run_CreatesFilesOnlyBelowTemporaryDirectory**: `--validate` runs as a process in an empty
working directory with `TMP`, `TEMP`, and `TMPDIR` set to an existing, watched temporary directory. It exits with 0; a
`yamllint_validation_*` directory of the tool was created below the temporary directory, and none remains afterwards;
the working directory is still empty. Other entries in the temporary directory are not the tool's and are not checked.
This scenario is tested by `YamlLintTool_Validate_Run_CreatesFilesOnlyBelowTemporaryDirectory`.

**YamlLintTool_Validate_Run_LeavesNoFilesInWorkingDirectory**: `--validate` runs as a process in an empty
working directory; it exits with 0 and the directory is still empty. This scenario is tested by
`YamlLintTool_Validate_Run_LeavesNoFilesInWorkingDirectory`.

**YamlLintTool_ConfigError_ReportsFileLineColumnAndExitsOne**: A configuration with an unknown
rule on line 3 is reported on stderr as `.yamllint.yaml(3,3): error: unknown rule ...`, nothing is
linted, and the exit code is 1. This scenario is tested by
`YamlLintTool_ConfigError_ReportsFileLineColumnAndExitsOne`.

**YamlLintTool_Format_Parsable_EmitsExpectedShape**,
**YamlLintTool_Format_GitHub_EmitsExpectedShape**, and
**YamlLintTool_Format_Json_EmitsExpectedShape**: The same file with trailing spaces is linted with
each format; the output is exactly the parsable line, exactly the workflow command, and a JSON
object with the problem, its `helpCommand`, and the summary. These scenarios are tested by the
tests of the same names.

**YamlLintTool_Format_DefaultUnderGitHubActions_IsGitHubAnnotations**: In a separate process the same file is linted
with no format and `GITHUB_ACTIONS=true`, with `-f auto` and `GITHUB_ACTIONS=false`, and with `-f standard` and
`GITHUB_ACTIONS=true`; the first prints the workflow command and the other two the standard report. This scenario is
tested by `YamlLintTool_Format_DefaultUnderGitHubActions_IsGitHubAnnotations`.

**YamlLintTool_Strict_WarningsOnly_ExitsTwo**: A file with only a warning exits with 0 without
`--strict` and with 2 with it. This scenario is tested by
`YamlLintTool_Strict_WarningsOnly_ExitsTwo`.

**YamlLintTool_NoWarnings_Provided_HidesWarnings**: `--no-warnings --strict` on a file with only
a warning prints nothing and exits with 0. This scenario is tested by
`YamlLintTool_NoWarnings_Provided_HidesWarnings`.

**YamlLintTool_ListFiles_Provided_PrintsSelectedFiles**: `--list-files` prints the YAML files that
would be linted, in order, and not the text file. This scenario is tested by
`YamlLintTool_ListFiles_Provided_PrintsSelectedFiles`.

**YamlLintTool_Lint_Problems_StandardOutputPointsToRuleHelp**: A file with two kinds of problems
is linted in the standard format; the output names `yamllint help` for each reported rule and the
help command. This scenario is tested by
`YamlLintTool_Lint_Problems_StandardOutputPointsToRuleHelp`.

**YamlLintTool_RuleHelp_ReportedRuleId_HasHelpTopic**: A file that triggers every reportable problem is linted in the
JSON format, with the line break rule set to Windows line breaks and the document end, octal values, empty values,
float values, key ordering, and quoted strings rules turned on. The file has a syntax error, no document start marker,
a nested key that is indented too far, trailing spaces, three blank lines, a long line, spaces before a colon, after a
comma, and after a hyphen, spaces inside a flow mapping and a flow sequence, a comment without a starting space, a
comment that is indented like neither entry, a truthy word, an octal number, an infinite value, an empty value, an
undeclared alias, a repeated key, an unquoted string, a key out of order, and no final line feed and no document end
marker. Together these cover all 23 implemented rules and `syntax`. Each distinct rule id of the report is one of
the implemented rules or `syntax`, every one of the 24 ids is reported, and the `helpCommand` of each problem, run as a
process, exits with code 0 and prints a card that has a *How to fix* section. This scenario is tested by
`YamlLintTool_RuleHelp_ReportedRuleId_HasHelpTopic`.

**YamlLintTool_ResultAlias_LegacyFlag_WritesResultsFile**: The `--validate` flag is
combined with `--result <path>.trx` (the legacy alias); a TRX file is created at the specified
path and the tool exits with code 0. This scenario is tested by
`YamlLintTool_ResultAlias_LegacyFlag_WritesResultsFile`.

**YamlLintTool_ValidateWithBadExtension_ExtensionInvalid_ReturnsNonZero**: The `--validate`
flag is combined with `--results <path>.bad` (unsupported extension); the tool exits with a
non-zero code and no file is created at the specified path. This scenario is tested by
`YamlLintTool_ValidateWithBadExtension_ExtensionInvalid_ReturnsNonZero`.

**YamlLintTool_HelpTopics_HelpVerb_ListsTopics**: The `help` command is passed as the
sole argument; the combined output has the "Help topics" header and lists every root topic as a row with its
id and description, contains no banner, and
the tool exits with code 0. This scenario is tested by
`YamlLintTool_HelpTopics_HelpVerb_ListsTopics`.

**YamlLintTool_HelpTopics_InstallGuidance_NamesToolPackage**: The tool is run as a process with `--help` and with
`help`; both outputs name `DemaConsulting.YamlLint.Tool`, the tool manifest, the local and the global install
commands, and `pip install yamllint`, and both exit with code 0. This scenario is tested by
`YamlLintTool_HelpTopics_InstallGuidance_NamesToolPackage`.

**YamlLintTool_HelpTopics_UnknownTopic_ReturnsUsageError**: The arguments
`help no-such-topic` name a topic that does not exist; the tool exits with code 2 and the
combined output names the topic. This scenario is tested by
`YamlLintTool_HelpTopics_UnknownTopic_ReturnsUsageError`.

**YamlLintTool_HelpExamples_AllCommandExamples_GiveStatedResults**: The catalog that the
tool ships is built, and every command example of every card is run against the built tool in a
scratch folder; each run gives the exit code and output fragment that its card states, and at
least one command example exists. This scenario is tested by
`YamlLintTool_HelpExamples_AllCommandExamples_GiveStatedResults`.

**YamlLintTool_HelpFlag_Provided_ListsFixOptions**: The `--help` flag is passed as the sole argument; the usage
text lists `--fix`, `--unsafe-fixes`, and `--dry-run` and the tool exits with code 0. This scenario is tested by
`YamlLintTool_HelpFlag_Provided_ListsFixOptions`.

**YamlLintTool_Fix_FileWithProblems_FixesFileAndLintsCleanAfterwards**: In a temporary directory, `--fix` is run as a
process on a file with trailing spaces; the output has the line of the changed file and the total, the file holds
the fixed text, the exit code is 0, and a lint of the file afterwards prints nothing. This scenario is tested by
`YamlLintTool_Fix_FileWithProblems_FixesFileAndLintsCleanAfterwards`.

**YamlLintTool_FixDryRun_FileWithProblems_ShowsDiffAndLeavesFile**: `--fix --dry-run` is run as a process; the output
has `would fix`, the diff, and `Would fix 1 problem in 1 file.`, the file is unchanged, and the exit code is 1. This
scenario is tested by `YamlLintTool_FixDryRun_FileWithProblems_ShowsDiffAndLeavesFile`.

**YamlLintTool_FixUnsafeFixes_UnsafeProblems_AreFixedOnlyWithTheOption**: In a temporary directory, `--fix` is run as a
process on a file with a truthy word and keys out of order, with `key-ordering` enabled; the file is unchanged, the
exit code is 1, and the output says `2 problems can also be fixed with --unsafe-fixes`. With `--fix --unsafe-fixes`
the file holds `true` and the sorted keys and the exit code is 0. This scenario is tested by
`YamlLintTool_FixUnsafeFixes_UnsafeProblems_AreFixedOnlyWithTheOption`.

**YamlLintTool_UnsafeFixes_WithoutFix_ReportsErrorAndExitsOne**: `--unsafe-fixes` without `--fix` is run as a process;
it prints an error that names both options and exits with code 1. This scenario is tested by
`YamlLintTool_UnsafeFixes_WithoutFix_ReportsErrorAndExitsOne`.

**YamlLintTool_Fix_RepeatedKey_IsLeftAndReportedAndExitsOne**: `--fix`, with and without `--unsafe-fixes`, is run as a
process on the file of issue 19, which repeats the key `tools`; the file is unchanged, the output reports
`key-duplicates`, and the exit code is 1. This scenario is tested by
`YamlLintTool_Fix_RepeatedKey_IsLeftAndReportedAndExitsOne`.

**YamlLintTool_Fix_RemainingError_ReportsItAndExitsOne**: `--fix` is run as a process on a file whose only problem is
a key too long to wrap; the problem is reported, nothing is fixed, and the exit code is 1. This scenario is tested by
`YamlLintTool_Fix_RemainingError_ReportsItAndExitsOne`.

**YamlLintTool_Fix_SyntaxError_LeavesFileAndExitsOne**: `--fix` is run as a process on a file with a syntax error and a
trailing space; the `syntax` problem is reported, the file is unchanged, and the exit code is 1. This scenario is
tested by `YamlLintTool_Fix_SyntaxError_LeavesFileAndExitsOne`.

**YamlLintTool_Fix_MissingPath_ReportsFailureAndFixesOtherPaths**: `--fix` is given a missing path and a file with a
problem; the failure is on stderr, the file is fixed, and the exit code is 1. This scenario is tested by
`YamlLintTool_Fix_MissingPath_ReportsFailureAndFixesOtherPaths`.

**YamlLintTool_Fix_RefusedFix_ReportsNoteAndKeepsExitCode**: A forbidden document start marker between two documents
cannot be removed without changing the data; stderr has the note with position and rule, the file is as it was, and
the exit code of the remaining warning is 0. This scenario is tested by
`YamlLintTool_Fix_RefusedFix_ReportsNoteAndKeepsExitCode`.

**YamlLintTool_Fix_BlockScalar_IsKeptAndReported**: In a temporary directory, `--fix` is run as a process on a file with
a literal block scalar whose header and one text line end with spaces and that has blank lines inside it, followed by a
key with a trailing space; the block scalar keeps its `|` style and its lines (no quotes or escapes), the spaces of the
header and of the key are gone, the notes `not fixed (trailing-spaces): ` and `not fixed (empty-lines): ` are on stderr,
the exit code is 1 because the problems remain, and a second run changes nothing. This scenario is tested by
`YamlLintTool_Fix_BlockScalar_IsKeptAndReported`.

**YamlLintTool_DryRun_WithoutFix_ReportsErrorAndExitsOne** and
**YamlLintTool_Fix_WithListFiles_ReportsErrorAndExitsOne**: `--dry-run` without `--fix`, and `--fix` with
`--list-files`, are run as processes; each prints an error that names both options and exits with code 1. These
scenarios are tested by the tests of the same names.

**YamlLintTool_FixJson_FileWithProblems_ReportsFixObject**: `--fix --dry-run -f json` is run; the report has the
`fix` object with `dryRun` true, `filesChanged` 1, and the diff of the file, and the exit code is 1. This scenario
is tested by `YamlLintTool_FixJson_FileWithProblems_ReportsFixObject`.

**YamlLintTool_FixJson_Problems_StateFixablePerProblem**: A file with trailing spaces and a key too long to wrap is
linted with `-f json`; the trailing-spaces problem is `fixable` true and the line-length problem false. This scenario
is tested by `YamlLintTool_FixJson_Problems_StateFixablePerProblem`.

**YamlLintTool_FixCancellation_CanceledRun_ReportsFailureAndExitsOne**: The cancellation request of Ctrl+C is raised
through the handler logic of the program, which is run in this process with `--fix`; the process is kept alive, the
cancellation is reported, the exit code is 1, and the file is unchanged. This scenario is tested by
`YamlLintTool_FixCancellation_CanceledRun_ReportsFailureAndExitsOne`.

**YamlLintTool_HelpTopics_FixingTopic_ExplainsFixAndLeadsToChildTopics**: `help fixing` prints a card that names
`--fix` and `--dry-run` and the commands of its three child topics, and `help fixing/json` prints the child card with
exit code 0. This scenario is tested by `YamlLintTool_HelpTopics_FixingTopic_ExplainsFixAndLeadsToChildTopics`.

**YamlLintTool_RuleHelp_RuleCard_StatesFixability**: `help new-lines`, `help line-length`, `help truthy`,
`help octal-values`, `help float-values`, `help key-ordering`, `help key-duplicates`, and `help syntax` print the line
`Fixable:` with `yes`, `partial`, `unsafe` (four times), and `no` (twice). This scenario is tested by
`YamlLintTool_RuleHelp_RuleCard_StatesFixability`.

The options `--unsafe-fixes` and the rules with unsafe fixes and without a fix are verified at the subsystem and unit
level in *Cli*, *Context*, *FixCommand*, and *HelpCommand*; the system tests above do not run `--unsafe-fixes` as a
process.
