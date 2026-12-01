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
- Explicit files are selected whatever their name, a file reached more than once is selected once, and the order
  follows the arguments.
- Invalid, missing, and unreadable paths are failures in the order found, and the other paths are still selected.
- Wildcards, character classes, and backslash escapes in an ignore block ignore exactly the files they describe;
  anchored and unanchored patterns match at their depth; a negation re-includes only what it matches.
- Requests and results cannot be changed by the caller, null values are rejected, and no path means the working
  directory.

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

**FileSelectionSubsystem_ExplicitFilesAndDuplicates_AreSelectedOnceInArgumentOrder**: A file with an unusual name, a
directory, a file inside that directory, and the unusual file again with another spelling are named. Each file appears
once, at the position of its first mention. This scenario is tested by
`FileSelectionSubsystem_ExplicitFilesAndDuplicates_AreSelectedOnceInArgumentOrder`.

**FileSelectionSubsystem_InvalidAndMissingPaths_AreFailuresInOrder**: An invalid path, a missing path, and a valid
directory are named. Both bad paths are failures in that order and the directory is still selected from. This
scenario is tested by `FileSelectionSubsystem_InvalidAndMissingPaths_AreFailuresInOrder`.

**FileSelectionSubsystem_UnreadableDirectory_IsFailureAndRunContinues**: A directory that the user may not list
becomes a failure that names it and the files of the other directory are selected (skipped where a directory cannot
be made unreadable). This scenario is tested by `FileSelectionSubsystem_UnreadableDirectory_IsFailureAndRunContinues`.

**FileSelectionSubsystem_WildcardAndEscapePatterns_IgnoreExpectedFiles**: An ignore block with a comment, a wildcard,
a double star with a question mark, a character class, and escaped number sign and exclamation mark ignores the
files that these patterns describe and no others. This scenario is tested by
`FileSelectionSubsystem_WildcardAndEscapePatterns_IgnoreExpectedFiles`.

**FileSelectionSubsystem_NegationScope_ReIncludesOnlyWhatItMatches**: A negation for an unrelated file leaves an
ignored directory ignored; a negation of the directory itself selects its files again. This scenario is tested by
`FileSelectionSubsystem_NegationScope_ReIncludesOnlyWhatItMatches`.

**FileSelectionSubsystem_AnchoredAndUnanchoredPatterns_MatchAtTheirDepth**: An anchored directory pattern ignores
only the top-level directory; a pattern without a slash ignores a directory at every depth. This scenario is tested
by `FileSelectionSubsystem_AnchoredAndUnanchoredPatterns_MatchAtTheirDepth`.

**FileSelectionSubsystem_NoPaths_SelectsFromWorkingDirectory**: Without paths the files of the whole working
directory are selected. This scenario is tested by `FileSelectionSubsystem_NoPaths_SelectsFromWorkingDirectory`.

**FileSelectionSubsystem_RequestLists_AreCopiedWhenAssigned**: Changing the lists that were assigned to a request
afterwards does not change the selection. This scenario is tested by
`FileSelectionSubsystem_RequestLists_AreCopiedWhenAssigned`.

**FileSelectionSubsystem_NullArguments_AreRejected**: A null request, a null list, and a null element are rejected.
This scenario is tested by `FileSelectionSubsystem_NullArguments_AreRejected`.

**FileSelectionSubsystem_Result_CannotBeChangedByCaller**: The list of files of a result refuses to be changed
through its collection interface. This scenario is tested by `FileSelectionSubsystem_Result_CannotBeChangedByCaller`.

**FileSelectionSubsystem_CanceledToken_ThrowsOperationCanceledException**: A token that is already canceled stops
the selection. This scenario is tested by `FileSelectionSubsystem_CanceledToken_ThrowsOperationCanceledException`.
