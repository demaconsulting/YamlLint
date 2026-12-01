## Configuration

### Verification Approach

The `Configuration` subsystem is verified by integration tests in `ConfigurationSubsystemTests.cs`. The tests write
configuration files and small directory trees in a temporary folder, find the files with the real
`SettingsLocator`, load them with the real `SettingsLoader`, and use the resulting settings with the real
`RuleCatalog` and the real `FileSelector`. The tests of the individual units are unit tests; the subsystem tests
prove that the units fit together the way the linting engine and the tool use them, including that a
configuration that loads is a configuration whose rules can be created. A copy of the configuration of this
repository is part of the tests as text, so that the shape of a real configuration (a preset, an ignore block, and
options of implemented and not yet implemented rules) is always exercised; a further test loads the repository's own
file when it can be found above the test assembly, and is skipped otherwise, so no requirement depends on it.
No mocking is used.

### Test Environment

N/A - standard test environment with a writable temporary folder. Every test uses its own folder and passes paths
explicitly, so the tests do not depend on the current directory.

### Acceptance Criteria

- All subsystem tests pass with zero failures.
- A configuration found by searching from a nested folder loads, with its preset, options, level overrides, and ignore
  patterns.
- A configuration that extends a file next to it loads and applies both files.
- A configuration with mistakes in several files reports all of them together, each with its file, line, and column,
  in the editor-friendly format, and produces no settings.
- The ignore patterns and file patterns of loaded settings select the expected files with the file selector.
- A configuration resolved from a nested folder gives the root that makes its ignore patterns apply to the files
  that are named relative to that folder.
- The options of loaded settings are accepted by the rules that the catalog creates, and settings built in code
  describe the same rules as the same settings loaded from text.

### Test Scenarios

**ConfigurationSubsystem_FileToSettings_LoadsDemaStyleConfig**: A configuration in the style of this repository's
own (a preset, an ignore block, and options) is found from a nested folder and loaded; the options, levels, and the
eight ignore patterns are as written. This scenario is tested by
`ConfigurationSubsystem_FileToSettings_LoadsDemaStyleConfig`.

**ConfigurationSubsystem_RepositoryConfiguration_LoadsWithoutErrors**: The repository's own configuration file is
loaded when it can be found; the test is skipped elsewhere and is supplementary evidence that is not linked to a
requirement. This scenario is tested by `ConfigurationSubsystem_RepositoryConfiguration_LoadsWithoutErrors`.

**ConfigurationSubsystem_ErrorsInSeveralFiles_AreReportedTogether**: A configuration with two mistakes extends a
file with a misspelled rule name; three errors are returned, the extending file's first, each with its file, line,
and column. This scenario is tested by `ConfigurationSubsystem_ErrorsInSeveralFiles_AreReportedTogether`.

**ConfigurationSubsystem_LoadedIgnoreAndYamlFiles_DriveFileSelection**: A configuration with file patterns and an
ignore block is loaded, and the file selector with those settings selects only the expected files. This scenario is
tested by `ConfigurationSubsystem_LoadedIgnoreAndYamlFiles_DriveFileSelection`.

**ConfigurationSubsystem_LoadedSettings_CreateRulesThroughCatalog**: Settings loaded from a configuration with
options of three implemented rules create every implemented rule through the catalog without problems. This scenario
is tested by `ConfigurationSubsystem_LoadedSettings_CreateRulesThroughCatalog`.

**ConfigurationSubsystem_InCodeSettings_MatchLoadedSettings**: Settings built from the relaxed preset in code and
the same settings loaded from text describe the same enabled state, levels, and options for every rule. This scenario
is tested by `ConfigurationSubsystem_InCodeSettings_MatchLoadedSettings`.

**ConfigurationSubsystem_DiscoveredConfigurationExtendsSibling_Loads**: A discovered configuration extends a file
next to it and both files take effect. This scenario is tested by
`ConfigurationSubsystem_DiscoveredConfigurationExtendsSibling_Loads`.

**ConfigurationSubsystem_ResolvedConfiguration_ProvidesRootForIgnorePatterns**: The resolver finds the configuration
of a tree from a nested working directory; the file selector, given the files by paths relative to the working
directory and the settings root of the result, ignores the folder that the configuration lists. This scenario is
tested by `ConfigurationSubsystem_ResolvedConfiguration_ProvidesRootForIgnorePatterns`.
