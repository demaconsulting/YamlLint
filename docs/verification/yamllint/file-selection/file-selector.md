### FileSelector

#### Verification Approach

`FileSelector` is verified with unit tests in `FileSelectorTests.cs`. The unit reads the file system, so the tests
build small directory trees in a unique temporary folder (the `TempDirectory` test helper) and select from them with
the real `IgnorePatternSet`; the file system is not mocked because its behavior (hidden directories, ordering,
relative paths) is part of what is verified. Every test passes the working directory explicitly, so the tests do not
depend on the current directory. The test of symbolic links creates a link when the platform allows it and is
skipped otherwise (Windows without the privilege); it is supplementary evidence and is not linked to a requirement.

#### Test Environment

N/A - standard test environment with a writable temporary folder.

#### Acceptance Criteria

- All unit tests pass with zero failures (the symbolic link test may be skipped where links cannot be created).
- Walking selects the files that match the YAML file patterns at any depth, including hidden directories.
- A named file is selected even when it does not match the YAML file patterns, but not when it is ignored.
- Ignored directories are skipped, a negation can re-include a file below an ignored directory, patterns are
  relative to the root, and nothing outside the root is ignored.
- A missing or invalid path is a failure and the other paths are still processed.
- The order is argument order, then ordinal order of the relative path; duplicates are selected once.
- The display path is relative with `/` inside the working directory and absolute with `/` outside.
- A canceled token throws `OperationCanceledException`.

#### Test Scenarios

**FileSelector_Select_Directory_SelectsMatchingFilesRecursively**: Matching and non-matching files at several depths;
only the matching ones are selected. This scenario is tested by
`FileSelector_Select_Directory_SelectsMatchingFilesRecursively`.

**FileSelector_Select_HiddenDirectory_IsWalked**: A workflow file in a hidden directory is selected. This scenario
is tested by `FileSelector_Select_HiddenDirectory_IsWalked`.

**FileSelector_Select_AnchoredYamlFilesPattern_SelectsOnlyTopLevel**: An anchored YAML file pattern selects only the
top level. This scenario is tested by `FileSelector_Select_AnchoredYamlFilesPattern_SelectsOnlyTopLevel`.

**FileSelector_Select_ExplicitFileNotMatchingPatterns_IsSelected**: A named file with an unusual name is selected.
This scenario is tested by `FileSelector_Select_ExplicitFileNotMatchingPatterns_IsSelected`.

**FileSelector_Select_ExplicitFileIgnored_IsNotSelected**: A named file that the ignore patterns cover is not
selected. This scenario is tested by `FileSelector_Select_ExplicitFileIgnored_IsNotSelected`.

**FileSelector_Select_IgnoredDirectory_IsSkipped**: A directory pattern skips the directory at any depth. This
scenario is tested by `FileSelector_Select_IgnoredDirectory_IsSkipped`.

**FileSelector_Select_NegationBelowIgnoredDirectory_KeepsFile**: The documented yamllint example: ignore a
directory and re-include files with a given suffix. This scenario is tested by
`FileSelector_Select_NegationBelowIgnoredDirectory_KeepsFile`.

**FileSelector_Select_RootDiffersFromWorkingDirectory_PatternsRelativeToRoot**: With the root below the working
directory, an anchored ignore pattern applies to the root and not to the working directory. This scenario is tested
by `FileSelector_Select_RootDiffersFromWorkingDirectory_PatternsRelativeToRoot`.

**FileSelector_Select_DirectoryOutsideRoot_IgnorePatternsDoNotApply**: A directory outside the root is walked and no
ignore pattern applies. This scenario is tested by
`FileSelector_Select_DirectoryOutsideRoot_IgnorePatternsDoNotApply`.

**FileSelector_Select_MissingPath_ReportsFailureAndContinues**: A missing path is a failure that names it and the
next path is still selected. This scenario is tested by
`FileSelector_Select_MissingPath_ReportsFailureAndContinues`.

**FileSelector_Select_InvalidPath_ReportsFailure**: A path with a null character is a failure. This scenario is
tested by `FileSelector_Select_InvalidPath_ReportsFailure`.

**FileSelector_Select_Directory_OrdersFilesByOrdinalPath**: Files created in a different order are returned in ordinal
order. This scenario is tested by `FileSelector_Select_Directory_OrdersFilesByOrdinalPath`.

**FileSelector_Select_ExplicitArguments_KeepArgumentOrder**: The result follows the order of the arguments. This
scenario is tested by `FileSelector_Select_ExplicitArguments_KeepArgumentOrder`.

**FileSelector_Select_DuplicatePaths_SelectsFileOnce**: A file reached by name, by directory, and by another
spelling is selected once. This scenario is tested by `FileSelector_Select_DuplicatePaths_SelectsFileOnce`.

**FileSelector_Select_DisplayPath_RelativeInsideAndAbsoluteOutside**: Display paths inside and outside the working
directory. This scenario is tested by `FileSelector_Select_DisplayPath_RelativeInsideAndAbsoluteOutside`.

**FileSelector_Select_NoPaths_UsesWorkingDirectory**: Without paths the working directory is walked. This scenario
is tested by `FileSelector_Select_NoPaths_UsesWorkingDirectory`.

**FileSelector_Select_NoWorkingDirectory_UsesCurrentDirectory**: Without a working directory the current directory
is used. This scenario is tested by `FileSelector_Select_NoWorkingDirectory_UsesCurrentDirectory`.

**FileSelector_Select_NoYamlFilePatterns_WalkSelectsNothing**: Without YAML file patterns walking selects nothing
and a named file is still selected. This scenario is tested by
`FileSelector_Select_NoYamlFilePatterns_WalkSelectsNothing`.

**FileSelector_Select_CanceledToken_ThrowsOperationCanceledException**: A canceled token stops the selection. This
scenario is tested by `FileSelector_Select_CanceledToken_ThrowsOperationCanceledException`.

**FileSelector_Select_SymbolicLinkToDirectory_IsNotFollowed**: A link to a directory is not followed (skipped where
links cannot be created). This scenario is tested by `FileSelector_Select_SymbolicLinkToDirectory_IsNotFollowed`.

**FileSelector_Select_NullRequest_ThrowsArgumentNullException**: A `null` request or list is rejected. This
scenario is tested by `FileSelector_Select_NullRequest_ThrowsArgumentNullException`.

**FileSelector_Records_SameValues_AreEqual**: The records compare by value. This scenario is tested by
`FileSelector_Records_SameValues_AreEqual`.
