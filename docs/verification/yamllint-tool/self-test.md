## SelfTest

### Verification Approach

The `SelfTest` subsystem is verified by integration tests defined in
`SelfTestSubsystemTests.cs`. Each test exercises `Validation.Run` with a real `Context` to
confirm that the subsystem produces correct output and result files across the supported
result-format options. No mocking is applied; `Context`, `Program`, and `PathHelpers` all
execute their real implementations. Temporary directories are used for result file output to
keep tests isolated and leave no permanent file-system side-effects.

### Test Environment

N/A - standard test environment.

### Acceptance Criteria

- All integration tests pass with zero failures.
- `Validation.Run` completes successfully with exit code 0 when no result file is requested, every
  self-test is reported as passed, and the summary reads `Total Tests: 6`, `Passed: 6`, `Failed: 0`.
- TRX and JUnit XML result files are generated, parse as XML with the correct root element, and hold a
  passed result for each of the six self-tests, when valid file paths are supplied.
- An unsupported result file extension produces exit code 1 and no file is created.
- A result file that cannot be written (missing directory) produces exit code 1 and no file.
- The lint and fix self-tests pass and appear, with their names, in the results file.

### Test Scenarios

**SelfTestSubsystem_ValidationWorkflow_NoResultFiles_CompletesSuccessfully**:
`Validation.Run` is called with a context that does not specify any results file and logs its output;
validation completes without error, exit code is 0, the validate flag is set, the log reports each of the
six self-tests as passed, and the summary is `Total Tests: 6`, `Passed: 6`, `Failed: 0`. This scenario is
tested by `SelfTestSubsystem_ValidationWorkflow_NoResultFiles_CompletesSuccessfully`.

**SelfTestSubsystem_ValidationWorkflow_WithTrxFile_GeneratesResults**: `Validation.Run` is
called with a context whose `ResultsFile` points to a temporary `.trx` path; a TRX file is created, it
parses as XML with a `TestRun` root and a `Passed` result for each of the six self-tests, and exit code
is 0. This scenario is tested
by `SelfTestSubsystem_ValidationWorkflow_WithTrxFile_GeneratesResults`.

**SelfTestSubsystem_ValidationWorkflow_WithJUnitFile_GeneratesResults**: `Validation.Run` is
called with a context whose `ResultsFile` points to a temporary `.xml` path; a JUnit XML file is created,
it parses as XML with a `testsuites` root and a test case without failure for each of the six self-tests,
and exit code is 0. This scenario is tested
by `SelfTestSubsystem_ValidationWorkflow_WithJUnitFile_GeneratesResults`.

**SelfTestSubsystem_ValidationWorkflow_WithBothResultFiles_GeneratesBothResults**: Two separate
`Validation.Run` calls are made, one targeting a `.trx` path and one targeting a `.xml` path;
both files are created and parse with the correct roots and contents, and exit code is 0 for each run. This
scenario is tested by
`SelfTestSubsystem_ValidationWorkflow_WithBothResultFiles_GeneratesBothResults`.

**SelfTestSubsystem_ValidationWorkflow_ResultsFolderIsFile_ReportsErrorAndFails**:
`Validation.Run` is called with a context whose `ResultsFile` is below an existing file, so its folder cannot
be created; no file exists afterward and `context.ExitCode` is 1. This scenario is tested by
`SelfTestSubsystem_ValidationWorkflow_ResultsFolderIsFile_ReportsErrorAndFails`.

**SelfTestSubsystem_ValidationWorkflow_WithUnsupportedExtension_EmitsErrorAndNoFile**:
`Validation.Run` is called with a context whose `ResultsFile` has a `.bad` extension; no file
is created at the specified path, `context.ExitCode` is 1, and an error message identifying the
unsupported format is written via `context.WriteError`. This scenario is tested by
`SelfTestSubsystem_ValidationWorkflow_WithUnsupportedExtension_EmitsErrorAndNoFile`.

**SelfTestSubsystem_ValidationWorkflow_LintTests_PassAndAppearInResults**: `Validation.Run` is
called with a context that logs its output and writes a `.trx` file; the exit code is 0, the log
reports each of `YamlLintTool_LintDetectsProblems`, `YamlLintTool_LintAcceptsCleanFile`,
`YamlLintTool_LintHonorsConfiguration`, and `YamlLintTool_FixRepairsProblems` as passed, and the TRX file holds
each of them with the outcome `Passed`. This scenario is tested by
`SelfTestSubsystem_ValidationWorkflow_LintTests_PassAndAppearInResults`.
