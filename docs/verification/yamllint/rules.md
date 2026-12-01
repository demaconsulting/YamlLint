## Rules

### Verification Approach

The `Rules` subsystem is verified by integration tests in `RulesSubsystemTests.cs`. The tests create rules
through the real `RuleCatalog`, read options through the real `OptionReader`, and check documents built by the
real `SourceDocument`. The tests of the individual rules are unit tests; the subsystem tests prove that the
units fit together. Because this version registers rules one unit at a time, the tests define a small rule of
their own and register it through the catalog's descriptor-list overload, so the proof of the collaboration
does not depend on which rules are implemented. No mocking is used.

### Test Environment

N/A - standard test environment.

### Acceptance Criteria

- All subsystem tests pass with zero failures.
- Every one of the 23 yamllint rule names can be created through the catalog without options and without
  problems, whether or not the rule is implemented.
- Invalid options are reported through the catalog, together, before any document is checked.
- A rule created through the catalog from validated options reports findings with the line and column of the
  violation in a document made by `SourceDocument`.
- Rules created from one catalog with different options do not influence each other.

### Test Scenarios

**RulesSubsystem_CatalogToRules_AllRuleIdsKnown_CreateWithoutProblems**: Every rule name of the catalog is
created without options. No creation reports a problem; an implemented rule is created with its own identifier
and any other rule is accepted without a rule. This scenario is tested by
`RulesSubsystem_CatalogToRules_AllRuleIdsKnown_CreateWithoutProblems`.

**RulesSubsystem_CatalogToRules_OptionsAndDocument_ProduceFindings**: A rule is created through the catalog with a
validated option that tightens its limit and then checks a two-line document; only the long second line is
reported, at the column after the limit. This scenario is tested by
`RulesSubsystem_CatalogToRules_OptionsAndDocument_ProduceFindings`.

**RulesSubsystem_CatalogToRules_InvalidOptions_ReportedBeforeChecking**: A rule is created with an option of the
wrong kind and an unknown option; no rule is created and both problems are reported by option name. This scenario
is tested by `RulesSubsystem_CatalogToRules_InvalidOptions_ReportedBeforeChecking`.

**RulesSubsystem_CatalogToRules_TwoRulesFromOneCatalog_AreIndependent**: The same rule type is created twice with
different limits and both check the same document; each applies its own limit. This scenario is tested by
`RulesSubsystem_CatalogToRules_TwoRulesFromOneCatalog_AreIndependent`.
