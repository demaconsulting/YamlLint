## Linting

### Verification Approach

The `Linting` subsystem is verified by integration tests in `LintingSubsystemTests.cs`. The tests use the real
rules from the catalog, the real file selection, and settings that are loaded from configuration text with the real
`SettingsLoader`; files are written to a unique temporary folder. The tests of the individual units are unit tests;
the subsystem tests prove that the engine, the rules, the settings, and the file selection fit together the way the
tool and applications use them. No mocking is used.

### Test Environment

N/A - standard test environment with a writable temporary folder. Every test uses its own folder and passes the
working directory explicitly, so the tests do not depend on the current directory.

### Acceptance Criteria

- All subsystem tests pass with zero failures.
- Every implemented rule has a sample text that makes it report through the engine, and the sample reports exactly
  that rule; a rule that is added to the catalog fails the test until its sample is added.
- A syntax error is reported as an error-level `syntax` problem, together with the problems of the line-based rules
  of the same file.
- Directive comments suppress by rule, by line, and by file, and do not suppress the syntax problem.
- The levels, the disabled rules, and the per-rule ignore patterns of loaded settings are honored.
- Problems are in line order and the counts of errors and warnings follow their levels.
- A loaded configuration with an ignore block, a file pattern, and a rule level selects and lints the expected files.
- A missing path and a file with invalid bytes are failures and the other files are still linted.
- A canceled token stops the run with an operation canceled exception.

### Test Scenarios

**LintingSubsystem_ImplementedRules_EachReportsThroughEngine**: A violating sample for each implemented rule is
linted with the default settings; each reports exactly its own rule, and the set of samples equals the set of
implemented rules. This scenario is tested by `LintingSubsystem_ImplementedRules_EachReportsThroughEngine`.

**LintingSubsystem_InvalidYaml_ReportsSyntaxProblemAndLineRulesStillRun**: A text with a bad indentation, a
trailing space, and no final line feed gives the trailing-spaces problem, the syntax problem, and the
new-line-at-end-of-file problem, in position order. This scenario is tested by
`LintingSubsystem_InvalidYaml_ReportsSyntaxProblemAndLineRulesStillRun`.

**LintingSubsystem_Directives_SuppressByRuleLineAndFile**: A rule list, a disable-line comment, and a disable-file
comment each suppress what they name, and a disable-all comment does not suppress a syntax problem. This scenario is
tested by `LintingSubsystem_Directives_SuppressByRuleLineAndFile`.

**LintingSubsystem_LevelsDisabledRulesAndRuleIgnore_AreHonored**: Settings loaded from text with a warning level, a
disabled rule, and a per-rule ignore block are used on a path that is ignored by the block and on one that is not.
This scenario is tested by `LintingSubsystem_LevelsDisabledRulesAndRuleIgnore_AreHonored`.

**LintingSubsystem_Problems_AreOrderedAndCounted**: A text with errors and warnings from four rules under the
relaxed preset gives the problems in line order, the counts of both levels, and a problem with all its fields. This
scenario is tested by `LintingSubsystem_Problems_AreOrderedAndCounted`.

**LintingSubsystem_ConfigurationFile_LintsSelectedFiles**: A configuration file with a preset, an ignore block, a
file pattern, and a rule level is loaded, and the files of its folder are linted with the folder as settings root;
the ignored folder and the file that does not match are not linted, and the problem has the configured level. This
scenario is tested by `LintingSubsystem_ConfigurationFile_LintsSelectedFiles`.

**LintingSubsystem_MissingAndInvalidFiles_DoNotStopRun**: A missing path, a file with invalid bytes, and a file with
a problem are linted together; two failures, one checked file, and one problem result. This scenario is tested by
`LintingSubsystem_MissingAndInvalidFiles_DoNotStopRun`.

**LintingSubsystem_CanceledToken_ThrowsOperationCanceledException**: A token that is already canceled stops the run.
This scenario is tested by `LintingSubsystem_CanceledToken_ThrowsOperationCanceledException`.
