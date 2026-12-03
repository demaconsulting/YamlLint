### Validation

#### Verification Approach

`Validation` is verified with unit tests defined in `ValidationTests.cs`. Tests supply a real
`Context` object (not mocked) with controlled arguments and assert on exit codes, output
content, and result files. `Program` and `PathHelpers` also execute their real implementations;
no test doubles are introduced. Temporary directories are used for result file paths to keep
tests isolated.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- `Validation.Run` throws `ArgumentNullException` for a null context argument.
- The validation summary output contains the exact lines "Total Tests: 6", "Passed: 6", and "Failed: 0".
- `context.ExitCode` is 0 when all sub-tests pass.
- TRX and JUnit XML result files are created, parse as XML with the correct root elements, and hold a
  passed result for each self-test, including the lint and fix self-tests.
- The three lint self-tests report `Passed`: problems are detected, a clean file is accepted, and a
  configuration with `--strict` is honored.
- An unsupported result file extension produces no file and an error message on the context.
- A result file that cannot be written produces an error on the context and exit code 1.

#### Test Scenarios

**Validation_Run_NullContext_ThrowsArgumentNullException**: `Validation.Run` is called with a
null context argument; an `ArgumentNullException` is thrown, confirming the null guard at the
unit boundary. This scenario is tested by
`Validation_Run_NullContext_ThrowsArgumentNullException`.

**Validation_Run_WithSilentContext_PrintsSummary**: `Validation.Run` is called with a silent
context that logs its output; the log contains the exact summary lines `Total Tests: 6`, `Passed: 6`, and
`Failed: 0`, confirming the summary is always produced. This scenario is tested by
`Validation_Run_WithSilentContext_PrintsSummary`.

**Validation_Run_WithSilentContext_ExitCodeIsZero**: `Validation.Run` is called with a silent
context; `context.ExitCode` is 0 after the run, confirming all sub-tests pass in the standard
environment. This scenario is tested by `Validation_Run_WithSilentContext_ExitCodeIsZero`.

**Validation_Run_WithTrxResultsFile_WritesTrxFile**: `Validation.Run` is called with a context
whose `ResultsFile` points to a temporary `.trx` path; a file is created at the specified path,
parses as XML with a `TestRun` root, and holds a `Passed` result for each of the six self-tests. This
scenario is tested by `Validation_Run_WithTrxResultsFile_WritesTrxFile`.

**Validation_Run_WithXmlResultsFile_WritesXmlFile**: `Validation.Run` is called with a context
whose `ResultsFile` points to a temporary `.xml` path; a file is created at the specified path,
parses as XML with a `testsuites` root, and holds a test case without failure for each of the six
self-tests. This scenario is tested by
`Validation_Run_WithXmlResultsFile_WritesXmlFile`.

**Validation_Run_ResultsFolderIsFile_ReportsErrorAndExitsOne**: `Validation.Run` is called with a context whose
`ResultsFile` is below an existing file, so its folder cannot be created; no file exists afterward, the
context's exit code is 1, and the log names `Error: Failed to write results file` once. This scenario is tested
by `Validation_Run_ResultsFolderIsFile_ReportsErrorAndExitsOne`.

**Validation_Run_ResultsFileInMissingDirectory_CreatesFolderAndWritesFile**: `Validation.Run` is called with a
context whose `ResultsFile` is two levels below a folder that does not exist; the folder is created, the results
file is written, and the exit code is 0. This scenario is tested by
`Validation_Run_ResultsFileInMissingDirectory_CreatesFolderAndWritesFile`.

**Validation_Run_WithUnsupportedResultsFormat_DoesNotWriteFile**: `Validation.Run` is called
with a context whose `ResultsFile` has a `.json` extension (unsupported); no file is created,
no exception is thrown, and an error message indicating the unsupported format is written to
the context. This scenario is tested by
`Validation_Run_WithUnsupportedResultsFormat_DoesNotWriteFile`.

**Validation_Run_LintDetectsProblems_ReportsPassed**: `Validation.Run` is called with a silent
context that logs its output; the log reports `YamlLintTool_LintDetectsProblems` as passed, which
means that a file with trailing spaces and a long line gave both problems with exit code 1. This
scenario is tested by `Validation_Run_LintDetectsProblems_ReportsPassed`.

**Validation_Run_LintAcceptsCleanFile_ReportsPassed**: The log of a validation run reports
`YamlLintTool_LintAcceptsCleanFile` as passed, which means that a clean file gave no output and
exit code 0. This scenario is tested by `Validation_Run_LintAcceptsCleanFile_ReportsPassed`.

**Validation_Run_LintHonorsConfiguration_ReportsPassed**: The log of a validation run reports
`YamlLintTool_LintHonorsConfiguration` as passed and no failed test, which means that a
configuration that makes `line-length` a warning and disables `trailing-spaces`, together with
`--strict`, gave exit code 2 and only the warning. This scenario is tested by
`Validation_Run_LintHonorsConfiguration_ReportsPassed`.

**Validation_Run_WithTrxResultsFile_IncludesLintTests**: `Validation.Run` is called with a `.trx`
results path; the file names the three lint tests and the fix test and records no failed outcome. This scenario is
tested by `Validation_Run_WithTrxResultsFile_IncludesLintTests`.

**Validation_Run_FixRepairsProblems_ReportsPassed**: The log of a validation run reports
`YamlLintTool_FixRepairsProblems` as passed, which means that `--fix` repaired a file with trailing spaces and
a long line, exit code 0, no line with trailing spaces or over 80 characters is left, and the lint of the
fixed file is clean. This scenario is tested by `Validation_Run_FixRepairsProblems_ReportsPassed`.
