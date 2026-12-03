## Utilities

### Verification Approach

The `Utilities` subsystem is verified by integration tests defined in
`UtilitiesSubsystemTests.cs`. Each test exercises `PathHelpers` through realistic
path-combination workflows to confirm that valid paths are resolved correctly, traversal attacks
are rejected, and the resulting paths can be used for actual directory creation. `PathHelpers`
has no dependencies on other tool units, so no mocking is required.

### Test Environment

N/A - standard test environment.

### Acceptance Criteria

- All integration tests pass with zero failures.
- Valid relative paths are combined correctly with no exception.
- Path traversal patterns (e.g., `../`) cause `ArgumentException` to be thrown.
- Absolute paths supplied as the relative argument cause `ArgumentException` to be thrown.
- Paths produced by `SafePathCombine` can be passed directly to `Directory.CreateDirectory`.

### Test Scenarios

**UtilitiesSubsystem_PathResolutionWorkflow_ValidPaths_ResolvesCorrectly**: Multiple valid
relative path arguments are combined with an absolute base path using `PathHelpers.SafePathCombine`;
each result equals `Path.Combine(base, relative)` exactly, is fully qualified, and resolves
(`Path.GetFullPath`) to exactly the expected file below the base directory. This scenario is tested by
`UtilitiesSubsystem_PathResolutionWorkflow_ValidPaths_ResolvesCorrectly`.

**UtilitiesSubsystem_NullInputs_ThrowsArgumentNullException**: A null base path and a null relative
path each cause an `ArgumentNullException`. This scenario is tested by
`UtilitiesSubsystem_NullInputs_ThrowsArgumentNullException`.

**UtilitiesSubsystem_PathTraversalValidation_DangerousPaths_ThrowsException**: Multiple path
traversal patterns (e.g., `../`, `subfolder/../../../`) are passed to `SafePathCombine`; an
`ArgumentException` is thrown for each traversal pattern and no traversal succeeds. This
scenario is tested by
`UtilitiesSubsystem_PathTraversalValidation_DangerousPaths_ThrowsException`.

**UtilitiesSubsystem_AbsolutePathRejection_ThrowsException**: Absolute paths (e.g.,
`/etc/passwd`, on Windows `C:\Windows\System32\file.txt`, and a rooted path that lies inside the base
directory) are passed as the relative path
argument to `SafePathCombine`; an `ArgumentException` is thrown for each and no injection
succeeds. This scenario is tested by
`UtilitiesSubsystem_AbsolutePathRejection_ThrowsException`.

**UtilitiesSubsystem_DirectoryCreationWorkflow_ValidPaths_CreatesDirectories**:
`PathHelpers.SafePathCombine` is used to compute a nested path, and the resulting path is
passed to `Directory.CreateDirectory`; the directory is created at the expected location within
the base directory. This scenario is tested by
`UtilitiesSubsystem_DirectoryCreationWorkflow_ValidPaths_CreatesDirectories`.

**UtilitiesSubsystem_OutputFileWorkflow_MissingFolder_CreatesFolderForFile**: A safe output path below a folder
that does not exist is prepared with `CreateParentDirectory` and then written; the file holds the written text.
This scenario is tested by `UtilitiesSubsystem_OutputFileWorkflow_MissingFolder_CreatesFolderForFile`.
