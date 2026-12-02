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
- A configuration with mistakes in several files reports all of them together, each with its file, and with its line
  and column when it has a position, in the editor-friendly format, and produces no settings.
- The ignore patterns and file patterns of loaded settings select the expected files with the file selector.
- A configuration resolved from a nested folder gives the root that makes its ignore patterns apply to the files
  that are named relative to that folder.
- The options of loaded settings are accepted by the rules that the catalog creates, and settings built in code
  describe the same rules as the same settings loaded from text.
- A configuration can be loaded from a file, from text, and from inline data; every rule name is accepted; an
  unknown rule name, an invalid option, and values of the wrong shape or type are reported together; and the options
  of a rule that is not implemented are accepted unchecked.
- A configuration is resolved from an explicit file, else explicit data, else the nearest file (including one named
  `.yamllint.yml`), else the defaults, and an unreadable explicit file gives diagnostics without a fallback.
- Settings cannot be changed through the collections that they return, and every rule always has settings.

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

**ConfigurationSubsystem_DiscoveredYmlConfiguration_LoadsSettings**: A configuration that exists only as
`.yamllint.yml` above the start folder is found and loaded. This scenario is tested by
`ConfigurationSubsystem_DiscoveredYmlConfiguration_LoadsSettings`.

**ConfigurationSubsystem_ParseText_LoadsSettings**: Configuration text with a preset and an option is loaded into
settings without a file. This scenario is tested by `ConfigurationSubsystem_ParseText_LoadsSettings`.

**ConfigurationSubsystem_ParseText_LoadsLocale**: The locale of configuration text is kept in the settings. This
scenario is tested by `ConfigurationSubsystem_ParseText_LoadsLocale`.

**ConfigurationSubsystem_ParseConfigData_PresetNameAndYaml_LoadSettings**: Inline data that is a preset name, and
inline data that is YAML text, are loaded into settings. This scenario is tested by
`ConfigurationSubsystem_ParseConfigData_PresetNameAndYaml_LoadSettings`.

**ConfigurationSubsystem_ExtendsMissingFile_IsReported**: A configuration that extends a file that does not exist
gives one error at the `extends` value and no settings. This scenario is tested by
`ConfigurationSubsystem_ExtendsMissingFile_IsReported`.

**ConfigurationSubsystem_ExtendsInvalidValue_IsReported**: An `extends` value that is a list, a mapping, or empty gives
one error that says what `extends` must be, and no settings. This scenario is tested by
`ConfigurationSubsystem_ExtendsInvalidValue_IsReported`.

**ConfigurationSubsystem_ExtendsCycle_IsReported**: Three files that extend each other in a ring, and a file that
extends itself, each give one error that names the cycle and no settings. This scenario is tested by
`ConfigurationSubsystem_ExtendsCycle_IsReported`.

**ConfigurationSubsystem_AllRuleNames_AreAccepted**: A configuration that enables each of the 23 rule names loads
with every rule enabled. This scenario is tested by `ConfigurationSubsystem_AllRuleNames_AreAccepted`.

**ConfigurationSubsystem_UnknownRuleAndInvalidOption_AreReportedWithoutSettings**: A configuration with an unknown
rule name and an invalid option of an implemented rule gives one error per problem, at its line, and no settings.
This scenario is tested by `ConfigurationSubsystem_UnknownRuleAndInvalidOption_AreReportedWithoutSettings`.

**ConfigurationSubsystem_InvalidValues_AreReportedTogether**: A configuration with an unknown key, a number for the
locale, a boolean file pattern, both ignore forms, a bad rule value, and a bad level reports all six together, in
line order, and gives no settings. This scenario is tested by
`ConfigurationSubsystem_InvalidValues_AreReportedTogether`.

**ConfigurationSubsystem_MalformedYaml_IsReportedWithPosition**: An unclosed flow sequence and a duplicate key are
reported as errors with a line and give no settings. This scenario is tested by
`ConfigurationSubsystem_MalformedYaml_IsReportedWithPosition`.

**ConfigurationSubsystem_Resolution_ExplicitFile_WinsOverDataAndDiscovery**: With an explicit file, inline data, and a
discoverable file that each set a different line length, the explicit file applies. This scenario is tested by
`ConfigurationSubsystem_Resolution_ExplicitFile_WinsOverDataAndDiscovery`.

**ConfigurationSubsystem_Resolution_InlineData_WinsOverDiscovery**: With inline data and a discoverable file, the
data applies and no file is reported. This scenario is tested by
`ConfigurationSubsystem_Resolution_InlineData_WinsOverDiscovery`.

**ConfigurationSubsystem_Resolution_DiscoveredFile_AppliesWhenNothingExplicit**: With nothing explicit, the
discovered file applies and its folder is the settings root. This scenario is tested by
`ConfigurationSubsystem_Resolution_DiscoveredFile_AppliesWhenNothingExplicit`.

**ConfigurationSubsystem_Resolution_NothingFound_UsesDefaultSettings**: With nothing explicit and no configuration
found, the default settings apply with the working directory as the root. The test is skipped on a machine where a
parent of the temporary folder holds a configuration. This scenario is tested by
`ConfigurationSubsystem_Resolution_NothingFound_UsesDefaultSettings`.

**ConfigurationSubsystem_Resolution_UnreadableExplicitFile_ReturnsDiagnosticsOnly**: A missing explicit file gives
diagnostics and no settings, and the discoverable file is not used instead. This scenario is tested by
`ConfigurationSubsystem_Resolution_UnreadableExplicitFile_ReturnsDiagnosticsOnly`.

**ConfigurationSubsystem_InCodeSettings_AreImmutableAndComplete**: The collections that settings return are
read-only when cast to their mutable interfaces, every rule always has settings, and a new instance enables no
rule. This scenario is tested by `ConfigurationSubsystem_InCodeSettings_AreImmutableAndComplete`.
