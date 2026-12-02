### LintCommand

#### Verification Approach

`LintCommand` is verified with unit tests defined in `LintCommandTests.cs`. Each test creates a
temporary working directory (`LintSandbox`), writes the configuration and the YAML files of the
scenario into it from C# strings, creates a real `Context` from the arguments, runs
`LintCommand.Run`, and asserts on the redirected console output and the exit code. The real
library, `ProblemFormatter`, and file system are used; no mocking is applied. Bad YAML is never
checked in as a file. The tests change process-wide state (current directory and console), so they
run in the sequential test collection.

#### Test Environment

N/A - standard test environment. The tests assume that no configuration file exists in a parent
directory of the temporary directory; every test but one writes its own `.yamllint.yaml` to make
this irrelevant.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- Problems go to stdout; configuration errors, failed paths, and cancellation go to stderr and
  make the exit code 1.
- The configuration precedence is `--config`, `--config-data`, the discovered file, the defaults.
- The exit code is 0, 1, or 2 as documented, and failures win over `--strict` warnings.
- With `--fix` the files are handed to the fix command after the configuration was resolved, and a configuration
  error or a cancellation fixes no file and exits with 1.

#### Test Scenarios

**LintCommand_Run_FileWithProblem_ReportsOnStdoutAndExitsOne**: A file with trailing spaces is
linted; stdout has the path, position, and rule, stderr is empty, and the exit code is 1. This
scenario is tested by `LintCommand_Run_FileWithProblem_ReportsOnStdoutAndExitsOne`.

**LintCommand_Run_CleanFile_PrintsNothingAndExitsZero**: A clean file prints nothing, not even a
banner, and exits with 0. This scenario is tested by
`LintCommand_Run_CleanFile_PrintsNothingAndExitsZero`.

**LintCommand_Run_NoPaths_LintsWorkingDirectoryRecursively**: Without paths, YAML files in the
working directory and below it are reported with relative paths, and a text file is not. This
scenario is tested by `LintCommand_Run_NoPaths_LintsWorkingDirectoryRecursively`.

**LintCommand_Run_NoConfigurationFile_UsesDefaultSettings**: Without any configuration, a line of
92 characters is reported as too long (limit 80). This scenario is tested by
`LintCommand_Run_NoConfigurationFile_UsesDefaultSettings`.

**LintCommand_Run_ConfigFileOption_OverridesDiscoveredConfiguration**: `-c` names a configuration
that disables the rule that the discovered configuration enables; the exit code is 0. This
scenario is tested by `LintCommand_Run_ConfigFileOption_OverridesDiscoveredConfiguration`.

**LintCommand_Run_ConfigDataOption_OverridesDiscoveredConfiguration**: `-d` with inline YAML
disables the rule; the exit code is 0. This scenario is tested by
`LintCommand_Run_ConfigDataOption_OverridesDiscoveredConfiguration`.

**LintCommand_Run_ConfigDataPresetName_AppliesPreset**: `--config-data relaxed` reports a long line
as a warning and exits with 0. This scenario is tested by
`LintCommand_Run_ConfigDataPresetName_AppliesPreset`.

**LintCommand_Run_ConfigurationInParentDirectory_IsDiscovered**: The working directory is below
the directory with the configuration; the configuration is used. This scenario is tested by
`LintCommand_Run_ConfigurationInParentDirectory_IsDiscovered`.

**LintCommand_Run_IgnoreInConfigurationFile_IsRelativeToItsDirectory**: A configuration in a
subfolder ignores a sibling file by name; the file is skipped and its sibling is reported. This
scenario is tested by `LintCommand_Run_IgnoreInConfigurationFile_IsRelativeToItsDirectory`.

**LintCommand_Run_InvalidConfiguration_WritesPositionedErrorsToStderrAndExitsOne**: A configuration
with a misspelled rule is reported on stderr as `file(3,3): error: unknown rule` with a suggestion
and the pointer to `yamllint help configuration`; stdout is empty and nothing is linted. This
scenario is tested by
`LintCommand_Run_InvalidConfiguration_WritesPositionedErrorsToStderrAndExitsOne`.

**LintCommand_Run_MissingConfigurationFile_ReportsErrorAndExitsOne**: `-c` names a file that does
not exist; stderr names it, with no line or column, and the exit code is 1. This scenario is tested by
`LintCommand_Run_MissingConfigurationFile_ReportsErrorAndExitsOne`.

**LintCommand_Run_InvalidConfigurationWithJson_ListsConfigurationFailure**: With `-f json`, an
invalid inline configuration still gives a JSON object with a `configuration` failure with its line,
and `exitCode` 1. This scenario is tested by
`LintCommand_Run_InvalidConfigurationWithJson_ListsConfigurationFailure`.

**LintCommand_Run_MissingConfigurationFileWithJson_ListsFailureWithoutPosition**: With `-f json`, `-c` names a file
that does not exist; the JSON object has a `configuration` failure that names the file and has neither `line` nor
`column`, no problems, and `exitCode` 1. This scenario is tested by
`LintCommand_Run_MissingConfigurationFileWithJson_ListsFailureWithoutPosition`.

**LintCommand_Run_MissingPath_ReportsFailureAndLintsOtherPaths**: A missing path is reported on
stderr, the other file is linted, and the exit code is 1. This scenario is tested by
`LintCommand_Run_MissingPath_ReportsFailureAndLintsOtherPaths`.

**LintCommand_Run_MissingPathWithJson_ListsFileFailure**: The JSON report lists the missing path
as a `file` failure without a position. This scenario is tested by
`LintCommand_Run_MissingPathWithJson_ListsFileFailure`.

**LintCommand_Run_FileWithInvalidEncoding_ReportsFailureAndExitsOne**: A file that is not UTF-8 is
reported as a failure on stderr, the exit code is 1, and a second file with a problem is still linted.
This scenario is tested by `LintCommand_Run_FileWithInvalidEncoding_ReportsFailureAndExitsOne`.

**LintCommand_Run_FileWithInvalidEncodingWithJson_ListsFailureAndLintsOtherFiles**: With
`--format json` the file that is not UTF-8 is the one `file` failure, without a position and with a
message, the problem of the second file is in `problems`, and `summary.failures` is 1. This scenario is
tested by `LintCommand_Run_FileWithInvalidEncodingWithJson_ListsFailureAndLintsOtherFiles`.

**LintCommand_Run_WarningsOnly_ExitsZero**, **LintCommand_Run_WarningsOnlyStrict_ExitsTwo**,
**LintCommand_Run_WarningsOnlyStrictNoWarnings_ExitsZero**,
**LintCommand_Run_ErrorsAndWarningsStrict_ExitsOne**, and
**LintCommand_Run_MissingPathAndWarningsStrict_ExitsOne**: A warning-only file exits with 0, with 2
under `--strict`, and with 0 and no output under `--strict --no-warnings`; an error with warnings
under `--strict` exits with 1; a failed path with warnings under `--strict` exits with 1. These
scenarios are tested by the tests of the same names.

**LintCommand_DetermineExitCode_Outcome_ReturnsExpectedCode**: The mapping of failures, errors,
warnings, and strict mode to 0, 1, or 2 is checked for eight combinations. This scenario is tested
by `LintCommand_DetermineExitCode_Outcome_ReturnsExpectedCode`.

**LintCommand_Run_NoFilesFound_WritesNoteAndExitsZero**: An empty directory gives a note on
stderr that no YAML files were found, no stdout, and exit code 0. This scenario is tested by
`LintCommand_Run_NoFilesFound_WritesNoteAndExitsZero`.

**LintCommand_Run_ListFiles_PrintsSelectedFilesWithoutLinting**: `--list-files` prints the files
that match `yaml-files` and are not ignored, in order, and no problems, with exit code 0. This
scenario is tested by `LintCommand_Run_ListFiles_PrintsSelectedFilesWithoutLinting`.

**LintCommand_Run_ListFilesWithMissingPath_ReportsFailureAndExitsOne**: `--list-files` with a
missing path writes the failure to stderr and exits with 1. This scenario is tested by
`LintCommand_Run_ListFilesWithMissingPath_ReportsFailureAndExitsOne`.

**LintCommand_Run_CanceledToken_ReportsCancellationAndExitsOne**: With a token that is already
canceled, the run reports that it was canceled instead of throwing, and the exit code is 1. This
scenario is tested by `LintCommand_Run_CanceledToken_ReportsCancellationAndExitsOne`.

**LintCommand_Run_SilentWithLog_HidesConsoleOutputAndLogsReport**: With `--silent` and `--log`, the
console is empty, the exit code is still 1, and the log holds the report. This scenario is tested
by `LintCommand_Run_SilentWithLog_HidesConsoleOutputAndLogsReport`.

**LintCommand_Run_NullContext_ThrowsArgumentNullException**: A null context is rejected. This
scenario is tested by `LintCommand_Run_NullContext_ThrowsArgumentNullException`.

**LintCommand_Run_FixOption_FixesFileInsteadOfOnlyReporting**: With `--fix`, a file with trailing spaces is
fixed and the output reports the fix and not the problem; the exit code is 0. This scenario is tested by
`LintCommand_Run_FixOption_FixesFileInsteadOfOnlyReporting`.

**LintCommand_Run_FixOptionWithInvalidConfiguration_FixesNoFileAndExitsOne**: With `--fix` and a configuration
with a misspelled rule, the error is on stderr, stdout is empty, the file is as it was, and the exit code is 1.
This scenario is tested by `LintCommand_Run_FixOptionWithInvalidConfiguration_FixesNoFileAndExitsOne`.

**LintCommand_RunWithCancellation_CanceledFixRun_ReportsFixCancellationAndExitsOne**: With `--fix` and a token
that is already canceled, stderr says `The fix run was canceled.`, the exit code is 1, and the file is as it was.
This scenario is tested by `LintCommand_RunWithCancellation_CanceledFixRun_ReportsFixCancellationAndExitsOne`.
