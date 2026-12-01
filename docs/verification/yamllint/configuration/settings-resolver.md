### SettingsResolver

#### Verification Approach

`SettingsResolver` is verified with unit tests in `SettingsResolverTests.cs`. The tests write configuration files in
a unique temporary folder (the `TempDirectory` test helper) and resolve from folders in it; the real
`SettingsLoader` and `SettingsLocator` are used and nothing is mocked. The search climbs to the file system root, so
the test that expects the defaults first checks that no parent of the temporary folder holds a configuration and is
skipped on a machine where one does; the other tests are not affected by such a file because the files they create
are nearer or are named explicitly.

#### Test Environment

N/A - standard test environment with a writable temporary folder.

#### Acceptance Criteria

- All unit tests pass with zero failures (the test for the defaults may be skipped on a machine with a configuration
  in a parent of the temporary folder).
- An explicit file wins over inline data and over a discoverable file; inline data wins over a discoverable file; the
  nearest file is found from a nested directory; otherwise the default settings apply.
- The settings root is the directory of the configuration file that was used, and the full path of the working
  directory for inline data and for the defaults, also when the working directory is given as a relative path.
- Configuration errors, a missing file, and an invalid file path are returned as diagnostics that name their source
  (the data source, the full path of a discovered file, or the explicit path as given).
- Invalid arguments are thrown by the call, and a canceled token makes the task throw.

#### Test Scenarios

**SettingsResolver_ResolveAsync_ExplicitFile_WinsAndRootIsItsDirectory**: A discoverable file, an explicit file in
another folder, and inline data are all present; the explicit file is used, and its folder is the root. This
scenario is tested by `SettingsResolver_ResolveAsync_ExplicitFile_WinsAndRootIsItsDirectory`.

**SettingsResolver_ResolveAsync_ConfigData_WinsOverDiscoveredFile**: Inline data (`relaxed`) wins over a discoverable
file; the root is the working directory and no file is reported. This scenario is tested by
`SettingsResolver_ResolveAsync_ConfigData_WinsOverDiscoveredFile`.

**SettingsResolver_ResolveAsync_InvalidConfigData_ReturnsDiagnosticsWithoutSettings**: Inline data with an unknown
rule gives one diagnostic from the source `<config-data>` and no settings, with a root. This scenario is tested by
`SettingsResolver_ResolveAsync_InvalidConfigData_ReturnsDiagnosticsWithoutSettings`.

**SettingsResolver_ResolveAsync_NoExplicitConfiguration_UsesNearestFileAndItsDirectory**: A file two levels above the
working directory is found and loaded; its folder is the root. This scenario is tested by
`SettingsResolver_ResolveAsync_NoExplicitConfiguration_UsesNearestFileAndItsDirectory`.

**SettingsResolver_ResolveAsync_ErrorsInDiscoveredFile_NameTheFullPath**: A discovered file with an unknown key gives
one diagnostic that names the file by its full path, with a line. This scenario is tested by
`SettingsResolver_ResolveAsync_ErrorsInDiscoveredFile_NameTheFullPath`.

**SettingsResolver_ResolveAsync_NothingFound_UsesDefaultsAndWorkingDirectoryRoot**: With nothing given or found, the
default settings apply and the root is the full path of the working directory that was given as a relative path.
This scenario is tested by `SettingsResolver_ResolveAsync_NothingFound_UsesDefaultsAndWorkingDirectoryRoot`.

**SettingsResolver_ResolveAsync_UnreadableExplicitFile_ReturnsDiagnostic**: A missing file and a path with a null
character each give one diagnostic that names the path as given, and a usable root. This scenario is tested by
`SettingsResolver_ResolveAsync_UnreadableExplicitFile_ReturnsDiagnostic`.

**SettingsResolver_ResolveAsync_InvalidArguments_ThrowFromTheCall**: A `null` working directory, an empty working
directory, and an empty file name are rejected by the call. This scenario is tested by
`SettingsResolver_ResolveAsync_InvalidArguments_ThrowFromTheCall`.

**SettingsResolver_ResolveAsync_CanceledToken_ThrowsOperationCanceledException**: A token that is already canceled
makes the returned task throw. This scenario is tested by
`SettingsResolver_ResolveAsync_CanceledToken_ThrowsOperationCanceledException`.
