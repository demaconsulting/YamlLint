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
- A directory with a configuration name, a missing start directory, and an invalid path never give a result.
- A `null` or empty argument is rejected.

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

**SettingsLocator_Find_InvalidArguments_ThrowsOrReturnsNull**: `null` and empty arguments throw, and a path with a
null character gives `null`. This scenario is tested by `SettingsLocator_Find_InvalidArguments_ThrowsOrReturnsNull`.
