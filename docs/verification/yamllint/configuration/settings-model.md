### SettingsModel

#### Verification Approach

`SettingsModel` is verified with unit tests in `SettingsModelTests.cs`. The unit has no I/O, so the tests use the
real settings, the real presets, and the real rule catalog without mocking. The presets are compared with the
tables of the yamllint documentation, written out in the tests, and each preset option is passed to the rule that
owns it through the catalog, so that a preset can never contain an option that the rule would reject. The overlay is
internal and is tested directly with hand-built layers, which pins each rule of the merge separately from the
loader.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- The default preset enables the thirteen documented rules at error level and the four documented rules at warning
  level, leaves six rules disabled, and uses the three documented file patterns.
- The relaxed preset has the documented levels and options and equals the default preset for the other rules.
- Every option of both presets is accepted by its rule.
- The overlay follows the documented merge: disable replaces, enable keeps, mappings merge option by option, a
  disabled base starts again, and top-level values replace when stated and are inherited otherwise.
- Settings are immutable, always hold all 23 rules, and reject rule names that yamllint does not define.

#### Test Scenarios

**YamlLintSettings_Default_RulesMatchDocumentedTable**: The enabled and disabled rules and their levels equal the
documented table and no option is set. This scenario is tested by
`YamlLintSettings_Default_RulesMatchDocumentedTable`.

**YamlLintSettings_Default_UsesYamllintFilePatternsAndNoIgnore**: The file patterns are `*.yaml`, `*.yml`, and
`.yamllint`; there is no ignore set and no locale. This scenario is tested by
`YamlLintSettings_Default_UsesYamllintFilePatternsAndNoIgnore`.

**YamlLintSettings_Relaxed_MatchesDocumentedTable**: The levels, options, and disabled rules of the relaxed preset
equal the documented table. This scenario is tested by `YamlLintSettings_Relaxed_MatchesDocumentedTable`.

**YamlLintSettings_Relaxed_KeepsDefaultForOtherRules**: Rules that relaxed does not mention equal the default
preset, and `line-length` differs. This scenario is tested by
`YamlLintSettings_Relaxed_KeepsDefaultForOtherRules`.

**YamlLintSettings_Presets_OptionsAreAcceptedByRules**: For both presets, every rule is created through the
catalog from its explicit options without a problem. This scenario is tested by
`YamlLintSettings_Presets_OptionsAreAcceptedByRules`.

**YamlLintSettings_Presets_HoldAllRulesAndDiffer**: Both presets hold the 23 rules in catalog order and differ.
This scenario is tested by `YamlLintSettings_Presets_HoldAllRulesAndDiffer`.

**YamlLintSettings_New_EnablesNoRuleAndUsesDefaultFilePatterns**: New settings have 23 disabled rules and the
default file patterns. This scenario is tested by `YamlLintSettings_New_EnablesNoRuleAndUsesDefaultFilePatterns`.

**YamlLintSettings_RulesInit_MissingRulesAreDisabledAndUnknownIsRejected**: A partial rule dictionary is completed
with disabled rules, and an unknown name is rejected. This scenario is tested by
`YamlLintSettings_RulesInit_MissingRulesAreDisabledAndUnknownIsRejected`.

**YamlLintSettings_Immutable_AssignedCollectionsAreCopied**: Changing the file pattern list, the rule dictionary, or
the option dictionary after assignment does not change the settings; null patterns are rejected. This scenario is
tested by `YamlLintSettings_Immutable_AssignedCollectionsAreCopied`.

**RuleSettings_Factories_BuildEnabledAndDisabledSettings**: The factories set level and options (a repeated option
name keeps the last value), the defaults are an error level and no options, and a null option is rejected. This
scenario is tested by `RuleSettings_Factories_BuildEnabledAndDisabledSettings`.

**RuleSettings_Options_NullNameOrValue_IsRejectedOnAssignment**: Options that are assigned directly are validated
like those of `Enable`: a dictionary with a null value or a null name throws `ArgumentNullException` at the
assignment, and a valid dictionary is copied. This scenario is tested by
`RuleSettings_Options_NullNameOrValue_IsRejectedOnAssignment`.

**YamlLintSettings_YamlFiles_CastToMutableCollection_CannotChangeSettings**: The file patterns of a new instance, of
assigned settings, and of the shared default and relaxed presets are not an array, are read-only when cast to
`IList<string>`, and reject a write; the settings and the shared defaults are unchanged afterward. This scenario is
tested by `YamlLintSettings_YamlFiles_CastToMutableCollection_CannotChangeSettings`.

**YamlLintSettings_WithRule_ReplacesOneRuleAndKeepsOriginal**: One rule is replaced in the result and the original
settings are unchanged. This scenario is tested by `YamlLintSettings_WithRule_ReplacesOneRuleAndKeepsOriginal`.

**YamlLintSettings_RuleAccess_UnknownId_ThrowsArgumentException**: `GetRule` and `WithRule` reject an unknown name
and null arguments. This scenario is tested by `YamlLintSettings_RuleAccess_UnknownId_ThrowsArgumentException`.

**YamlLintSettings_WithRules_MapsEveryRuleInCatalogOrder**: The map is called once for each rule in catalog order,
the original is unchanged, and a map that returns null is rejected. This scenario is tested by
`YamlLintSettings_WithRules_MapsEveryRuleInCatalogOrder`.

**SettingsOverlay_Apply_DisableReplacesBaseRule**: A layer that disables a rule leaves disabled settings without
the options or ignore set of the base. This scenario is tested by `SettingsOverlay_Apply_DisableReplacesBaseRule`.

**SettingsOverlay_Apply_EnableKeepsBaseLevelAndOptions**: A layer that only enables an enabled base rule leaves its
level and options. This scenario is tested by `SettingsOverlay_Apply_EnableKeepsBaseLevelAndOptions`.

**SettingsOverlay_Apply_MappingMergesOptionsAndReplacesStatedParts**: A mapping that sets one option keeps the other
options, the level, and the ignore set of the base; a mapping that states a level and an ignore set replaces them.
This scenario is tested by `SettingsOverlay_Apply_MappingMergesOptionsAndReplacesStatedParts`.

**SettingsOverlay_Apply_BaseDisabledRule_StartsFresh**: A rule that relaxed disables and a layer enables starts at
the error level with only the stated option. This scenario is tested by
`SettingsOverlay_Apply_BaseDisabledRule_StartsFresh`.

**SettingsOverlay_Apply_TopLevelValuesReplaceWhenStatedAndInheritOtherwise**: File patterns, ignore set, and locale
are replaced when stated and inherited otherwise. This scenario is tested by
`SettingsOverlay_Apply_TopLevelValuesReplaceWhenStatedAndInheritOtherwise`.
