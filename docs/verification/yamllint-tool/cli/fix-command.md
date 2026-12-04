### FixCommand

#### Verification Approach

`FixCommand` is verified with unit tests defined in `FixCommandTests.cs`. Each test creates a temporary
working directory (`LintSandbox`), writes the configuration and the YAML files of the scenario into it from C#
strings, creates a real `Context` from `--fix` and the arguments of the scenario, runs the fix through
`LintCommand.Run` (which resolves the configuration and calls `FixCommand`), and asserts on the redirected console
output, the text of the files, and the exit code. Two tests call `FixCommand.RunAsync` directly with the default
settings and with null arguments. The real library, `ProblemFormatter`, and file system are used; no mocking is
applied. Bad YAML is never checked in as a file. The tests change process-wide state (current directory and
console), so they run in the sequential test collection.

#### Test Environment

N/A - standard test environment. Most tests write their own `.yamllint.yaml` or give `--config-data`, so that no
configuration file in a parent directory of the temporary directory changes a result. The test of a file that
cannot be written needs the read-only attribute of Windows and is skipped on the other platforms.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- The files that have fixable problems are rewritten and nothing else is; a file that no fix changed is not
  written, and a file with a syntax error is never changed.
- The output has one line for each changed file and a total in the text formats, the `fix` object in the JSON
  format, and the remaining problems in the format that `--format` selects.
- The exit code is that of the remaining problems and failures (0, 1, or 2), and a dry run that would change a file
  exits with at least 1.
- A dry run writes no file and prints the unified diff of each change.
- The fixes that rewrite a value or sort keys are applied only with `--unsafe-fixes`, also in a dry run; without it
  the file is unchanged and the output says how many problems the option would fix.
- A repeated key is never fixed, with or without `--unsafe-fixes`, is reported as not fixable, and exits with 1.
- A fix that the library refused is a note on stderr and does not change the exit code by itself.

#### Test Scenarios

**FixCommand_RunAsync_FixableFile_RewritesFileAndReportsFixes**: A file with five fixable problems is rewritten;
the output is the line with the counts per rule and the total, stderr is empty, and the exit code is 0. This
scenario is tested by `FixCommand_RunAsync_FixableFile_RewritesFileAndReportsFixes`.

**FixCommand_RunAsync_OneProblemInOneFile_UsesSingularNouns**: One problem in one file is reported as `1 problem`
and `1 file`. This scenario is tested by `FixCommand_RunAsync_OneProblemInOneFile_UsesSingularNouns`.

**FixCommand_RunAsync_SeveralFiles_FixesEachAndSumsTheCounts**: Without paths, the working directory is fixed
recursively; two files are fixed, the clean file is not mentioned, and the total is `Fixed 2 problems in 2
files.` This scenario is tested by `FixCommand_RunAsync_SeveralFiles_FixesEachAndSumsTheCounts`.

**FixCommand_RunAsync_CleanFile_PrintsNothingAndDoesNotWriteTheFile**: A clean file with an old modification
time prints nothing, exits with 0, and keeps its modification time. This scenario is tested by
`FixCommand_RunAsync_CleanFile_PrintsNothingAndDoesNotWriteTheFile`.

**FixCommand_RunAsync_SettingsAndPaths_FixesTheNamedFile**: The unit is called directly with the default settings
and a path; the file is fixed. This scenario is tested by `FixCommand_RunAsync_SettingsAndPaths_FixesTheNamedFile`.

**FixCommand_RunAsync_NullArguments_ThrowsArgumentNullException**: A null context and null settings are rejected.
This scenario is tested by `FixCommand_RunAsync_NullArguments_ThrowsArgumentNullException`.

**FixCommand_RunAsync_RemainingError_ReportsItAndExitsOne**: A file with trailing spaces and a key too long to wrap
is fixed as far as possible; the standard report lists the long line, the summary, and the rule help, and the exit
code is 1. This scenario is tested by `FixCommand_RunAsync_RemainingError_ReportsItAndExitsOne`.

**FixCommand_RunAsync_ForbiddenBraces_AreReportedAndNotRemoved**: A flow mapping that the configuration forbids is
reported and left; the exit code is 1. This scenario is tested by
`FixCommand_RunAsync_ForbiddenBraces_AreReportedAndNotRemoved`.

**FixCommand_RunAsync_RemainingWarning_ExitCodeFollowsStrictAndNoWarnings**: A remaining warning gives exit code 0,
with `--strict` exit code 2, and with `--strict --no-warnings` exit code 0 and no warning in the report. This
scenario is tested by `FixCommand_RunAsync_RemainingWarning_ExitCodeFollowsStrictAndNoWarnings`.

**FixCommand_RunAsync_DryRun_WritesNothingShowsDiffAndExitsOne**: A dry run leaves the file, prints `would fix`, the
unified diff, and `Would fix 1 problem in 1 file.`, and exits with 1. This scenario is tested by
`FixCommand_RunAsync_DryRun_WritesNothingShowsDiffAndExitsOne`.

**FixCommand_RunAsync_DryRunSeveralProblems_UsesPluralNouns**: A dry run of two files leaves both and counts in the
plural. This scenario is tested by `FixCommand_RunAsync_DryRunSeveralProblems_UsesPluralNouns`.

**FixCommand_RunAsync_DryRunNothingToFix_PrintsNothingAndExitsZero**: A dry run of a clean file prints nothing and
exits with 0. This scenario is tested by `FixCommand_RunAsync_DryRunNothingToFix_PrintsNothingAndExitsZero`.

**FixCommand_RunAsync_DryRunWithChanges_ExitCodeIsAtLeastOne**: A dry run with a change and a remaining warning
exits with 1, and with 2 under `--strict`; the warning is reported. This scenario is tested by
`FixCommand_RunAsync_DryRunWithChanges_ExitCodeIsAtLeastOne`.

**FixCommand_RunAsync_DryRunNothingToChangeWithWarning_ExitsZero**: A dry run of a file whose only problem is a
warning that no fix repairs reports the warning and exits with 0. This scenario is tested by
`FixCommand_RunAsync_DryRunNothingToChangeWithWarning_ExitsZero`.

**FixCommand_RunAsync_RefusedFix_WritesNoteToStderrAndKeepsExitCodeOfRemainingProblems**: Of two forbidden
document start markers, the first is removed and the second is refused; stderr has
`a.yaml:2:1: not fixed (document-start): ...`, the warning remains in the report, and the exit code is 0. This
scenario is tested by `FixCommand_RunAsync_RefusedFix_WritesNoteToStderrAndKeepsExitCodeOfRemainingProblems`.

**FixCommand_RunAsync_RefusedFixStrict_ExitsTwo**: With only the refused fix to report and `--strict`, the exit code
is 2, the note is on stderr, and the file is unchanged. This scenario is tested by
`FixCommand_RunAsync_RefusedFixStrict_ExitsTwo`.

**FixCommand_RunAsync_LiteralBlockLongLine_PrintsTheReasonAndExitsOne**: The literal block of issue 21 with a limit of
120 is not changed; stderr has the note `a.yaml:4:121: not fixed (line-length):` with the literal reason, the problem is
reported, and the exit code is 1.
This scenario is tested by `FixCommand_RunAsync_LiteralBlockLongLine_PrintsTheReasonAndExitsOne`.

**FixCommand_RunAsync_ShaPinnedUsesWithComment_KeepsTheCommentAndPrintsTheReason**: A SHA-pinned action with its
version comment that is too long for 80 columns is not changed, and stderr says that the comment is never moved off its
line. This scenario is tested by `FixCommand_RunAsync_ShaPinnedUsesWithComment_KeepsTheCommentAndPrintsTheReason`.

**FixCommand_RunAsync_SyntaxError_LeavesFileUnchangedAndExitsOne**: A file with a syntax error and a trailing space
is not changed; the `syntax` problem is reported and the exit code is 1. This scenario is tested by
`FixCommand_RunAsync_SyntaxError_LeavesFileUnchangedAndExitsOne`.

**FixCommand_RunAsync_MissingPath_ReportsFailureAndFixesOtherPaths**: A missing path is on stderr, the other file is
fixed, and the exit code is 1. This scenario is tested by
`FixCommand_RunAsync_MissingPath_ReportsFailureAndFixesOtherPaths`.

**FixCommand_RunAsync_ReadOnlyFile_ReportsCannotWriteTheFile**: On Windows, a file with the read-only attribute is
reported as a failure (`cannot write the file`), the exit code is 1, and the file is as it was. This scenario is
tested by `FixCommand_RunAsync_ReadOnlyFile_ReportsCannotWriteTheFile`.

**FixCommand_RunAsync_CrLfFileWithByteOrderMark_KeepsEncodingAndLineEndings**: A UTF-8 file with a byte order mark
and CRLF line endings keeps both after the fix; only the trailing spaces are gone. This scenario is tested by
`FixCommand_RunAsync_CrLfFileWithByteOrderMark_KeepsEncodingAndLineEndings`.

**FixCommand_RunAsync_DisabledRule_IsNotFixed**: A rule that the configuration disables is not fixed, and nothing is
printed. This scenario is tested by `FixCommand_RunAsync_DisabledRule_IsNotFixed`.

**FixCommand_RunAsync_IgnoredFile_IsNotFixed**: A file that the `ignore` setting covers is left, and its sibling is
fixed. This scenario is tested by `FixCommand_RunAsync_IgnoredFile_IsNotFixed`.

**FixCommand_RunAsync_DisableLineDirective_IsNotFixed**: A line with a `disable-line` directive for the rule keeps
its trailing spaces and the next line is fixed. This scenario is tested by
`FixCommand_RunAsync_DisableLineDirective_IsNotFixed`.

**FixCommand_RunAsync_JsonFormat_ReportsFixObjectAndFixableProblems**: The JSON report has the `fix` object that
lists the changed file only, with its counts and passes and without a diff, and the remaining problem with `fixable`
false. This scenario is tested by `FixCommand_RunAsync_JsonFormat_ReportsFixObjectAndFixableProblems`.

**FixCommand_RunAsync_JsonFormatDryRun_ReportsDiffAndNothingWritten**: The JSON report of a dry run has the diff and
`written` false. This scenario is tested by `FixCommand_RunAsync_JsonFormatDryRun_ReportsDiffAndNothingWritten`.

**FixCommand_RunAsync_JsonFormatRefusedFix_ListsRefusedFix**: The JSON report lists the refused fix with its rule,
position, message, and reason, and its problem as fixable. This scenario is tested by
`FixCommand_RunAsync_JsonFormatRefusedFix_ListsRefusedFix`.

**FixCommand_RunAsync_JsonFormatForbiddenBraces_ProblemIsNotFixable**: A problem that has no fix is `fixable` false
and the `fix` object lists no file. This scenario is tested by
`FixCommand_RunAsync_JsonFormatForbiddenBraces_ProblemIsNotFixable`.

**FixCommand_RunAsync_UnsafeProblemsWithoutUnsafeFixes_LeavesFileAndReportsHowToFixThem**: A file with a truthy word, an
octal number, and keys out of order is not changed by a plain `--fix`, the three problems are reported, exit code 1, and
the line `3 problems can also be fixed with --unsafe-fixes` follows the summary. This scenario is tested by
`FixCommand_RunAsync_UnsafeProblemsWithoutUnsafeFixes_LeavesFileAndReportsHowToFixThem`.

**FixCommand_RunAsync_UnsafeFixes_AreAppliedOnlyWithTheOption**: With `--unsafe-fixes` the same file becomes
`a: 8` and `b: true` in order, exit code 0; with `--unsafe-fixes --dry-run` the file is unchanged, `would fix` is
written, and the exit code is 1; neither prints the hint. This scenario is tested by
`FixCommand_RunAsync_UnsafeFixes_AreAppliedOnlyWithTheOption`.

**FixCommand_RunAsync_UnsafeFixes_FoldsQuotedValueWithLineFeeds**: A double-quoted value of two long words joined by an
escaped line feed, with long words not allowed, is not changed by a plain `--fix`, which prints
`1 problem can also be fixed with --unsafe-fixes` and exits 1; with `--unsafe-fixes` it becomes a folded block with a
blank line between the words, and the exit code is 0. This scenario is tested by
`FixCommand_RunAsync_UnsafeFixes_FoldsQuotedValueWithLineFeeds`.

**FixCommand_RunAsync_RepeatedKey_IsNeverFixedAndExitsOne**: For the file of issue 19, with and without
`--unsafe-fixes`, only the document start is added, the repeated key is the only problem, `fixable` and `unsafeFixable`
are false, the summary count is 0, and the exit code is 1. This scenario is tested by
`FixCommand_RunAsync_RepeatedKey_IsNeverFixedAndExitsOne`.

**FixCommand_RunAsync_JsonFormatUnsafeProblem_ReportsUnsafeFixable**: In the JSON report, a truthy problem has `fixable`
false and `unsafeFixable` true, and the summary counts one. This scenario is tested by
`FixCommand_RunAsync_JsonFormatUnsafeProblem_ReportsUnsafeFixable`.

**FixCommand_RunAsync_ParsableFormat_ReportsRemainingProblemsOneLineEach**: With `-f parsable`, the fix line is
followed by one line for each remaining problem, and there is no rule help. This scenario is tested by
`FixCommand_RunAsync_ParsableFormat_ReportsRemainingProblemsOneLineEach`.

**FixCommand_RunAsync_GitHubFormat_ReportsRemainingProblemsAsAnnotations**: With `-f github`, the remaining problem
is an error annotation. This scenario is tested by
`FixCommand_RunAsync_GitHubFormat_ReportsRemainingProblemsAsAnnotations`.

**FixCommand_RunAsync_SilentWithLog_FixesHidesConsoleOutputAndLogsReport**: With `--silent` and `--log`, the console
is empty, the file is fixed, and the log holds the report. This scenario is tested by
`FixCommand_RunAsync_SilentWithLog_FixesHidesConsoleOutputAndLogsReport`.

**FixCommand_RunAsync_CanceledToken_ReportsCancellationAndExitsOne**: With a token that is already canceled, the
run reports that the fix run was canceled, the exit code is 1, and the file is as it was. This scenario is tested by
`FixCommand_RunAsync_CanceledToken_ReportsCancellationAndExitsOne`.

**FixCommand_RunAsync_ConfigurationFailureWithJson_ListsFailureAndChangesNothing**: A configuration file that does
not exist is a `configuration` failure in the JSON report, without a `fix` object, and the file is as it was. This
scenario is tested by `FixCommand_RunAsync_ConfigurationFailureWithJson_ListsFailureAndChangesNothing`.

**FixCommand_RunAsync_NoYamlFiles_WritesNoteAndExitsZero**: An empty directory gives the note that no YAML files
were found, with and without `--dry-run`, an empty stdout, and exit code 0. This scenario is tested by
`FixCommand_RunAsync_NoYamlFiles_WritesNoteAndExitsZero`.
