### Context

#### Verification Approach

`Context` is verified with unit tests defined in `ContextTests.cs`. Because `Context` depends
only on .NET BCL types (`Console`, `StreamWriter`), no mocking or test doubles are required.
Tests call `Context.Create` with controlled argument arrays, inspect the resulting properties
and exit codes, and verify output written to captured streams.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- All flag properties are correctly set for each recognized argument.
- `ArgumentException` is thrown for all unknown or malformed arguments, for `--dry-run` or `--unsafe-fixes` without
  `--fix`, and for `--fix`
  with `--list-files`.
- `ExitCode` is 1 after `WriteError` is called, 2 after `RequestExitCode(2)` without an error, and
  0 otherwise.
- Silent mode suppresses console output but does not affect the log file.

#### Test Scenarios

**Context_Create_NoArguments_ReturnsDefaultContext**: `Context.Create` is called with an empty argument array; all
boolean flags are false, `ResultsFile` is null, `HeadingDepth` is 1, `Paths` is empty, `Format` is standard (with no
`GITHUB_ACTIONS` in the injected environment), and exit code is 0. This scenario is tested by
`Context_Create_NoArguments_ReturnsDefaultContext`.

**Context_Create_VersionFlag_SetsVersionTrue**: `Context.Create` is called with `["--version"]`;
the `Version` property is true. This scenario is tested by
`Context_Create_VersionFlag_SetsVersionTrue`.

**Context_Create_ShortVersionFlag_SetsVersionTrue**: `Context.Create` is called with `["-v"]`;
the `Version` property is true. This scenario is tested by
`Context_Create_ShortVersionFlag_SetsVersionTrue`.

**Context_Create_HelpFlag_SetsHelpTrue**: `Context.Create` is called with `["--help"]`; the
`Help` property is true. This scenario is tested by `Context_Create_HelpFlag_SetsHelpTrue`.

**Context_Create_ShortHelpFlag_H_SetsHelpTrue**: `Context.Create` is called with `["-h"]`; the
`Help` property is true. This scenario is tested by
`Context_Create_ShortHelpFlag_H_SetsHelpTrue`.

**Context_Create_ShortHelpFlag_Question_SetsHelpTrue**: `Context.Create` is called with `["-?"]`;
the `Help` property is true. This scenario is tested by
`Context_Create_ShortHelpFlag_Question_SetsHelpTrue`.

**Context_Create_SilentFlag_SetsSilentTrue**: `Context.Create` is called with `["--silent"]`;
the `Silent` property is true. This scenario is tested by
`Context_Create_SilentFlag_SetsSilentTrue`.

**Context_Create_ValidateFlag_SetsValidateTrue**: `Context.Create` is called with
`["--validate"]`; the `Validate` property is true. This scenario is tested by
`Context_Create_ValidateFlag_SetsValidateTrue`.

**Context_Create_ResultsFlag_SetsResultsFile**: `Context.Create` is called with
`["--results", "output.trx"]`; `ResultsFile` equals `"output.trx"`. This scenario is tested by
`Context_Create_ResultsFlag_SetsResultsFile`.

**Context_Create_LogFlag_OpensLogFile**: `Context.Create` is called with
`["--log", "<tmp>.log"]` and then `WriteLine` is called with a test message; the log file is
created and contains the test message. This scenario is tested by
`Context_Create_LogFlag_OpensLogFile`.

**Context_Create_UnknownArgument_ThrowsArgumentException**: `Context.Create` is called with
`["--unknown"]`; an `ArgumentException` containing "Unsupported argument" is thrown. This
scenario is tested by `Context_Create_UnknownArgument_ThrowsArgumentException`.

**Context_Create_LogFlag_WithoutValue_ThrowsArgumentException**: `Context.Create` is called
with `["--log"]` (value missing); an `ArgumentException` is thrown. This scenario is tested by
`Context_Create_LogFlag_WithoutValue_ThrowsArgumentException`.

**Context_Create_ResultsFlag_WithoutValue_ThrowsArgumentException**: `Context.Create` is called
with `["--results"]` (value missing); an `ArgumentException` is thrown. This scenario is tested
by `Context_Create_ResultsFlag_WithoutValue_ThrowsArgumentException`.

**Context_Create_ResultAliasFlag_SetsResultsFile**: `Context.Create` is called with
`["--result", "output.trx"]` (legacy alias); `ResultsFile` equals `"output.trx"`, identical to
the `--results` flag behavior. This scenario is tested by
`Context_Create_ResultAliasFlag_SetsResultsFile`.

**Context_Create_ResultAliasFlag_WithoutValue_ThrowsArgumentException**: `Context.Create` is
called with `["--result"]` (value missing); an `ArgumentException` is thrown. This scenario is
tested by `Context_Create_ResultAliasFlag_WithoutValue_ThrowsArgumentException`.

**Context_Create_DepthFlag_SetsHeadingDepth**: `Context.Create` is called with
`["--depth", "3"]`; `HeadingDepth` equals 3. This scenario is tested by
`Context_Create_DepthFlag_SetsHeadingDepth`.

**Context_Create_NoDepthFlag_ReturnsDefaultHeadingDepth**: `Context.Create` is called with an
empty argument array; `HeadingDepth` equals 1 (the default; valid range is 1–6). This scenario
is tested by `Context_Create_NoDepthFlag_ReturnsDefaultHeadingDepth`.

**Context_Create_DepthFlag_WithoutValue_ThrowsArgumentException**: `Context.Create` is called
with `["--depth"]` (value missing); an `ArgumentException` is thrown. This scenario is tested
by `Context_Create_DepthFlag_WithoutValue_ThrowsArgumentException`.

**Context_Create_DepthFlag_NonIntegerValue_ThrowsArgumentException**: `Context.Create` is
called with `["--depth", "abc"]`; an `ArgumentException` is thrown. This scenario is tested by
`Context_Create_DepthFlag_NonIntegerValue_ThrowsArgumentException`.

**Context_Create_DepthFlag_ZeroValue_ThrowsArgumentException**: `Context.Create` is called with
`["--depth", "0"]` (below the minimum of 1); an `ArgumentException` is thrown. This scenario
is tested by `Context_Create_DepthFlag_ZeroValue_ThrowsArgumentException`.

**Context_Create_DepthFlag_ExceedsMaxValue_ThrowsArgumentException**: `Context.Create` is
called with `["--depth", "7"]` (above the maximum of 6); an `ArgumentException` is thrown.
This scenario is tested by `Context_Create_DepthFlag_ExceedsMaxValue_ThrowsArgumentException`.

**Context_WriteLine_NotSilent_WritesToConsole**: A non-silent `Context` calls `WriteLine` with
a test message; the message appears on standard output. This scenario is tested by
`Context_WriteLine_NotSilent_WritesToConsole`.

**Context_WriteLine_Silent_DoesNotWriteToConsole**: A silent `Context` (created with
`["--silent"]`) calls `WriteLine`; standard output receives nothing, confirming `--silent`
suppresses normal output. This scenario is tested by
`Context_WriteLine_Silent_DoesNotWriteToConsole`.

**Context_WriteError_Silent_DoesNotWriteToConsole**: A silent `Context` calls `WriteError`;
standard error receives nothing, confirming `--silent` also suppresses error output. This
scenario is tested by `Context_WriteError_Silent_DoesNotWriteToConsole`.

**Context_WriteError_SetsErrorExitCode**: A `Context` calls `WriteError`; `ExitCode` is 1
after the call. This scenario is tested by `Context_WriteError_SetsErrorExitCode`.

**Context_WriteError_NotSilent_WritesToConsole**: A non-silent `Context` calls `WriteError`
with a test message; the message appears on standard error. This scenario is tested by
`Context_WriteError_NotSilent_WritesToConsole`.

**Context_WriteError_WritesToLogFile**: A `Context` created with
`["--silent", "--log", "<tmp>.log"]` calls `WriteError` with a test message; the message appears
in the log file, confirming errors are always written to the log regardless of `--silent`. This
scenario is tested by `Context_WriteError_WritesToLogFile`.

**Context_Create_LogFlag_InvalidPath_ThrowsInvalidOperationException**:
`Context.Create` is called with `["--log", "/invalid/\x00path.log"]`; an
`InvalidOperationException` is thrown because the log file cannot be opened. This
scenario is tested by `Context_Create_LogFlag_InvalidPath_ThrowsInvalidOperationException`.

**Context_Create_LogFlag_MissingFolder_CreatesLogFile**: `--log` names a path two levels below a folder that
does not exist; the context creates the folder and the log file, and a written line appears in the log. This
scenario is tested by `Context_Create_LogFlag_MissingFolder_CreatesLogFile`.

**Context_Create_LogFlag_FolderCannotBeCreated_ThrowsInvalidOperationException**: `--log` names a path whose
folder is an existing file; `InvalidOperationException` is thrown with a message that starts with
`Failed to open log file`. This scenario is tested by
`Context_Create_LogFlag_FolderCannotBeCreated_ThrowsInvalidOperationException`.

**Context_Create_PathArguments_SetsPathsInOrder**: `Context.Create` is called with
`["src", "--strict", "docs/a.yaml", "."]`; `Paths` is `src`, `docs/a.yaml`, `.` and `Strict` is
true. This scenario is tested by `Context_Create_PathArguments_SetsPathsInOrder`.

**Context_Create_ArgumentsAfterDoubleDash_AreTreatedAsPaths**: Arguments after `--` that look like
options become paths. This scenario is tested by
`Context_Create_ArgumentsAfterDoubleDash_AreTreatedAsPaths`.

**Context_Create_LoneDash_ThrowsArgumentException**: A lone `-` is rejected as an unsupported
argument. This scenario is tested by `Context_Create_LoneDash_ThrowsArgumentException`.

**Context_Create_OptionWithValue_FollowedByOption_ThrowsArgumentException**: For each option that takes
a value (`--log`, `--results`, `--result`, `--depth`, `-c`, `--config`, `-d`, `--config-data`, `-f`,
`--format`), the next argument is a recognized option (`--validate`, `--silent`, `--strict`, `-s`,
`--no-warnings`, `--list-files`, `--format`, `-v`, or `--`); an `ArgumentException` names the option and
the option that was found in place of its value. This scenario is tested by
`Context_Create_OptionWithValue_FollowedByOption_ThrowsArgumentException`.

**Context_Create_ConfigDataFlag_ValueStartsWithDash_SetsConfigData**: The value of `-d` is
`--- {extends: default}`, which starts with a dash but is not an option; it is accepted as the
configuration data. This scenario is tested by
`Context_Create_ConfigDataFlag_ValueStartsWithDash_SetsConfigData`.

**Context_WriteLine_LogWriteFails_ReportsOnceAndDoesNotThrow**: The log stream of a context fails on
every write; `WriteLine` and `WriteNote` do not throw, the console output is intact, stderr reports the
loss of the log exactly once, and `ExitCode` is 1. This scenario is tested by
`Context_WriteLine_LogWriteFails_ReportsOnceAndDoesNotThrow`.

**Context_WriteError_SilentLogWriteFails_FailsRunWithoutThrowing**: The same failure in a silent
context writes nothing to the console, does not throw, and `ExitCode` is 1. This scenario is tested by
`Context_WriteError_SilentLogWriteFails_FailsRunWithoutThrowing`.

**Context_Dispose_LogCloseFails_DoesNotThrow**: The log stream fails when it is closed; `Dispose` does
not throw, also when called twice. This scenario is tested by
`Context_Dispose_LogCloseFails_DoesNotThrow`.

**Context_Create_ConfigFlag_SetsConfigFile** and **Context_Create_ConfigDataFlag_SetsConfigData**:
`-c`/`--config` set `ConfigFile` and `-d`/`--config-data` set `ConfigData`. These scenarios are
tested by the tests of the same names.

**Context_Create_ConfigAndConfigData_ThrowsArgumentException**: Giving both configuration options,
in either order, throws an `ArgumentException` that says they cannot be used together. This
scenario is tested by `Context_Create_ConfigAndConfigData_ThrowsArgumentException`.

**Context_Create_OptionWithValue_WithoutValue_ThrowsArgumentException**: `-c`, `--config`, `-d`,
`--config-data`, `-f`, and `--format` as the last argument throw an `ArgumentException`. This
scenario is tested by `Context_Create_OptionWithValue_WithoutValue_ThrowsArgumentException`.

**Context_Create_FormatFlag_SetsFormat**: Each of the four format names, in any case, sets
`Format`. This scenario is tested by `Context_Create_FormatFlag_SetsFormat`.

**Context_Create_FormatFlag_UnknownFormat_ThrowsArgumentExceptionListingFormats**: An unknown
format name throws an `ArgumentException` that names the value and the five values. This scenario
is tested by `Context_Create_FormatFlag_UnknownFormat_ThrowsArgumentExceptionListingFormats`.

**Context_Create_AutoFormat_UnderGitHubActions_IsGitHub**: With an injected environment that has
`GITHUB_ACTIONS=true` (in any case), no format option and `-f auto` both give the `GitHub` format. This scenario is
tested by `Context_Create_AutoFormat_UnderGitHubActions_IsGitHub`.

**Context_Create_AutoFormat_OutsideGitHubActions_IsStandard**: With no `GITHUB_ACTIONS`, or a value other than
`true`, the default and `-f auto` give `Standard`. This scenario is tested by
`Context_Create_AutoFormat_OutsideGitHubActions_IsStandard`.

**Context_Create_ExplicitFormat_UnderGitHubActions_IsUnchanged**: With `GITHUB_ACTIONS=true`, each explicit
format name still gives its own format. This scenario is tested by
`Context_Create_ExplicitFormat_UnderGitHubActions_IsUnchanged`.

**Context_Create_StrictFlag_SetsStrict**, **Context_Create_NoWarningsFlag_SetsNoWarnings**, and
**Context_Create_ListFilesFlag_SetsListFiles**: `-s`/`--strict`, `--no-warnings`, and
`--list-files` set `Strict`, `NoWarnings`, and `ListFiles`. These scenarios are tested by the tests
of the same names.

**Context_RequestExitCode_Two_ExitCodeIsTwo**: After `RequestExitCode(2)` on a context without
errors, `ExitCode` is 2. This scenario is tested by `Context_RequestExitCode_Two_ExitCodeIsTwo`.

**Context_RequestExitCode_LowerBoundaryCodes_AreAccepted**: Requests of 0 and 1 are accepted and
`ExitCode` equals the request. This scenario is tested by
`Context_RequestExitCode_LowerBoundaryCodes_AreAccepted`.

**Context_RequestExitCode_OutOfRange_ThrowsAndKeepsExitCode**: Requests of -1, 3, `int.MinValue`,
and `int.MaxValue` throw `ArgumentOutOfRangeException` for `exitCode` and leave `ExitCode` at 0.
This scenario is tested by `Context_RequestExitCode_OutOfRange_ThrowsAndKeepsExitCode`.

**Context_RequestExitCode_LowerAfterHigher_KeepsHighest**: A request of 1 after a request of 2
leaves `ExitCode` at 2. This scenario is tested by
`Context_RequestExitCode_LowerAfterHigher_KeepsHighest`.

**Context_ExitCode_ErrorAndRequestedTwo_ReturnsTwo**: After `WriteError` and `RequestExitCode(2)`,
`ExitCode` is 2, the larger of the two. This scenario is tested by
`Context_ExitCode_ErrorAndRequestedTwo_ReturnsTwo`.

**Context_WriteNote_NotSilent_WritesToErrorWithoutFailing**: `WriteNote` writes to stderr, not to
stdout, and `ExitCode` stays 0. This scenario is tested by
`Context_WriteNote_NotSilent_WritesToErrorWithoutFailing`.

**Context_WriteNote_SilentWithLog_WritesOnlyToLogFile**: With `--silent` and `--log`, `WriteNote`
writes nothing to the console and the note to the log file. This scenario is tested by
`Context_WriteNote_SilentWithLog_WritesOnlyToLogFile`.

**Context_Create_FixFlag_SetsFixOnly**: `--fix` sets `Fix` and leaves `DryRun` false. This scenario is tested by
`Context_Create_FixFlag_SetsFixOnly`.

**Context_Create_FixAndDryRunFlags_SetsBoth**: `--fix` and `--dry-run`, in either order, set both. This scenario is
tested by `Context_Create_FixAndDryRunFlags_SetsBoth`.

**Context_Create_FixAndDryRunWithOtherOptions_ParsesAllOfThem**: The two flags are mixed with the format, strict,
no-warnings, configuration, and path options; every option is kept. This scenario is tested by
`Context_Create_FixAndDryRunWithOtherOptions_ParsesAllOfThem`.

**Context_Create_FixAfterDoubleDash_IsTreatedAsPath**: `--fix` after `--` is a path and does not request a fix.
This scenario is tested by `Context_Create_FixAfterDoubleDash_IsTreatedAsPath`.

**Context_Create_DryRunWithoutFix_ThrowsArgumentException**: `--dry-run` without `--fix` throws an
`ArgumentException` that says it can only be used together with `--fix`. This scenario is tested by
`Context_Create_DryRunWithoutFix_ThrowsArgumentException`.

**Context_Create_FixAndUnsafeFixesFlags_SetsBoth** and **Context_Create_FixDryRunAndUnsafeFixes_ParsesAllOfThem**:
`--fix` and `--unsafe-fixes`, in either order, and together with `--dry-run`, set all of them, and a plain `--fix`
leaves `UnsafeFixes` false. These scenarios are tested by the tests of the same names.

**Context_Create_UnsafeFixesWithoutFix_ThrowsArgumentException**: `--unsafe-fixes` without `--fix` throws an
`ArgumentException` that says it can only be used together with `--fix`. This scenario is tested by
`Context_Create_UnsafeFixesWithoutFix_ThrowsArgumentException`.

**Context_Create_FixWithListFiles_ThrowsArgumentException** and
**Context_Create_FixDryRunWithListFiles_ThrowsArgumentException**: `--fix` with `--list-files`, in either order,
and with `--dry-run` as well, throws an `ArgumentException` that says they cannot be used together. These
scenarios are tested by the tests of the same names.
