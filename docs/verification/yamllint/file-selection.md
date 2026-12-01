## FileSelection

### Verification Approach

The `FileSelection` subsystem is verified by integration tests in `FileSelectionSubsystemTests.cs`. The tests build
real directory trees in a temporary folder, parse the ignore patterns with the real `IgnorePatternSet` from text in
the style of a configuration file, and select with the real `FileSelector`. The tests of the individual units are
unit tests; the subsystem tests prove that the units fit together the way the configuration and linting subsystems
use them. No mocking is used.

### Test Environment

N/A - standard test environment. Every test uses its own temporary folder and passes the working directory
explicitly, so the tests do not depend on the current directory.

### Acceptance Criteria

- All subsystem tests pass with zero failures.
- An ignore block with comments and blank lines, together with the default YAML file patterns, selects exactly the
  expected files, including hidden ones, and skips ignored directories.
- A negation pattern re-includes a file below an ignored directory.
- A missing path is reported as a failure and the files of the other paths are still selected.
- Selecting twice from the same tree gives the same files in the same order, sorted by ordinal comparison.
- A canceled token stops the selection with an operation canceled exception.

### Test Scenarios

**FileSelectionSubsystem_ConfigIgnoreAndYamlFiles_SelectExpectedFiles**: A tree with sources, a generated folder, a
vendor folder, a hidden workflow folder, and a `.yamllint` file is selected with an ignore block that has a comment,
a blank line, an anchored directory pattern, and an unanchored directory pattern. The hidden files and the sources
are selected and the ignored folders are skipped. This scenario is tested by
`FileSelectionSubsystem_ConfigIgnoreAndYamlFiles_SelectExpectedFiles`.

**FileSelectionSubsystem_NegationBelowIgnoredDirectory_KeepsFile**: A directory is ignored and one file below it
is re-included by a negation; only that file of the directory is selected. This scenario is tested by
`FileSelectionSubsystem_NegationBelowIgnoredDirectory_KeepsFile`.

**FileSelectionSubsystem_MissingAndPresentPaths_FailureDoesNotStopRun**: A missing path followed by an existing
directory gives one failure that names the missing path and the files of the directory. This scenario is tested by
`FileSelectionSubsystem_MissingAndPresentPaths_FailureDoesNotStopRun`.

**FileSelectionSubsystem_SelectTwice_GivesSameOrder**: Two selections from the same tree are equal and ordered by
ordinal comparison. This scenario is tested by `FileSelectionSubsystem_SelectTwice_GivesSameOrder`.

**FileSelectionSubsystem_CanceledToken_ThrowsOperationCanceledException**: A token that is already canceled stops
the selection. This scenario is tested by `FileSelectionSubsystem_CanceledToken_ThrowsOperationCanceledException`.
