### SettingsLocator

#### Verification Approach

`SettingsLocator` is verified with unit tests in `SettingsLocatorTests.cs`. The unit only checks whether files
exist, so the tests build small directory trees in a unique temporary folder (the `TempDirectory` test helper) and
search from folders in them; the file system is not mocked. The search climbs to the file system root, so the test
that expects no result first checks that no parent of the temporary folder holds a configuration and is skipped on a
machine where one does; the other tests are not affected by such a file because the files they create are nearer.

#### Test Environment

N/A - standard test environment with a writable temporary folder.

#### Acceptance Criteria

- All unit tests pass with zero failures (the test for no result may be skipped on a machine with a configuration in
  a parent of the temporary folder).
- Each of the three names is found in the start directory and in a parent directory.
- Within one directory the names are preferred in the documented order, and the nearest directory wins.
- A directory with a configuration name, a missing start directory, and an invalid path never give a result, and an
  invalid path does not throw.
- A `null` start directory throws `ArgumentNullException`, an empty one throws `ArgumentException`, and a relative
  start directory is resolved against the current directory.
- The list of recognized names cannot be changed by a caller.

#### Test Scenarios

**SettingsLocator_FileNames_AreTheThreeYamllintNamesInOrder**: The recognized names are `.yamllint`,
`.yamllint.yaml`, and `.yamllint.yml` in that order. This scenario is tested by
`SettingsLocator_FileNames_AreTheThreeYamllintNamesInOrder`.

**SettingsLocator_Find_FileInStartDirectory_ReturnsFullPath**: Each name is found in the start directory. This
scenario is tested by `SettingsLocator_Find_FileInStartDirectory_ReturnsFullPath`.

**SettingsLocator_Find_FileInParent_ReturnsParentFile**: A file two levels above the start directory is found. This
scenario is tested by `SettingsLocator_Find_FileInParent_ReturnsParentFile`.

**SettingsLocator_Find_SeveralNamesInOneDirectory_PrefersDocumentedOrder**: With several names in one directory, the
earlier name in the documented order wins. This scenario is tested by
`SettingsLocator_Find_SeveralNamesInOneDirectory_PrefersDocumentedOrder`.

**SettingsLocator_Find_NestedConfigurations_NearestWins**: A file in a nested directory wins over a file with a
higher-priority name in the parent. This scenario is tested by
`SettingsLocator_Find_NestedConfigurations_NearestWins`.

**SettingsLocator_Find_DirectoryWithConfigurationName_IsNotAFile**: A directory named like a configuration is
skipped. This scenario is tested by `SettingsLocator_Find_DirectoryWithConfigurationName_IsNotAFile`.

**SettingsLocator_Find_NoConfiguration_ReturnsNull**: No configuration up to the root gives `null`. This scenario is
tested by `SettingsLocator_Find_NoConfiguration_ReturnsNull`.

**SettingsLocator_Find_MissingStartDirectory_ReturnsNull**: A start directory that does not exist gives `null` even
when a parent has a configuration. This scenario is tested by `SettingsLocator_Find_MissingStartDirectory_ReturnsNull`.

**SettingsLocator_Find_NullStartDirectory_ThrowsArgumentNullException**: A `null` start directory throws. This
scenario is tested by `SettingsLocator_Find_NullStartDirectory_ThrowsArgumentNullException`.

**SettingsLocator_Find_EmptyStartDirectory_ThrowsArgumentException**: An empty start directory throws
`ArgumentException` itself, not the null variant. This scenario is tested by
`SettingsLocator_Find_EmptyStartDirectory_ThrowsArgumentException`.

**SettingsLocator_Find_InvalidPath_ReturnsNull**: A path with a null character cannot name a directory and gives
`null` without an exception. This scenario is tested by `SettingsLocator_Find_InvalidPath_ReturnsNull`.

**SettingsLocator_Find_RelativeStartDirectory_ResolvesAgainstCurrentDirectory**: A start directory given as a path
relative to the current directory is resolved against it, and the full path of the file is returned. The test is
skipped when the temporary folder is on another drive than the current directory, where no relative path exists.
This scenario is tested by `SettingsLocator_Find_RelativeStartDirectory_ResolvesAgainstCurrentDirectory`.

**SettingsLocator_FileNames_CastToMutableCollection_CannotChangeSearch**: The list of file names is read-only when
cast to `IList<string>`, is not an array, and a write attempt does not change which file is found. This scenario is
tested by `SettingsLocator_FileNames_CastToMutableCollection_CannotChangeSearch`.
