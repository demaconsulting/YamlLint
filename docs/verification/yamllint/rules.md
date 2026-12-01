## Rules

### Verification Approach

The `Rules` subsystem is verified by integration tests in `RulesSubsystemTests.cs`. The tests create rules
through the real `RuleCatalog`, read options through the real `OptionReader`, and check documents built by the
real `SourceDocument`. The tests of the individual rules are unit tests; the subsystem tests prove that the
units fit together. The tests of the catalog contract define a small rule of their own and register it through the
catalog's descriptor-list overload, so the proof of that collaboration does not depend on which rules are
implemented; the tests of the implemented rules go through the real catalog and are written over the list of
implemented rules, so a rule that is added later is covered by them without a change. No mocking is used.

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
- Every implemented rule is created through the catalog with its defaults and rejects an option that it does not
  have.
- A value of the wrong kind or out of range for an option of an implemented rule is reported with the option name,
  and the options of a rule that is not implemented are accepted without being checked.
- The lists of the catalog cannot be changed by callers.
- On a document that violates several implemented rules, each rule reports its own findings at the right
  positions, and a document that violates one rule produces findings of that rule only.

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

**RulesSubsystem_ImplementedRules_CreateFromCatalog_AcceptDefaultsAndRejectUnknownOption**: Every implemented rule is
created through the real catalog without options, with its own identifier and without problems, and is rejected with
a problem that names an option that no rule has. This scenario is tested by
`RulesSubsystem_ImplementedRules_CreateFromCatalog_AcceptDefaultsAndRejectUnknownOption`.

**RulesSubsystem_ImplementedRules_OneDocument_EachRuleReportsItsFindings**: A document with a trailing space and a
carriage return and line feed on its first line, three blank lines, and a last line that is one character too long
and has no final terminator is checked with every implemented rule; each rule reports its own finding at its own line
and column. This scenario is tested by `RulesSubsystem_ImplementedRules_OneDocument_EachRuleReportsItsFindings`.

**RulesSubsystem_ImplementedRules_SingleViolation_OnlyThatRuleReports**: Five documents, each with exactly one kind of
violation, are checked with every implemented rule; only the rule that the document violates reports. This scenario is
tested by `RulesSubsystem_ImplementedRules_SingleViolation_OnlyThatRuleReports`.

**RulesSubsystem_Catalog_Lists_CannotBeChangedByCallers**: The lists of known and implemented rules are read-only when
cast to `IList<string>`, and a rule is still created from an implemented name. This scenario is tested by
`RulesSubsystem_Catalog_Lists_CannotBeChangedByCallers`.

**RulesSubsystem_UnimplementedRules_OptionsOfEveryKind_AreAcceptedWithoutRule**: Every rule that is known but not
implemented accepts options of every kind, including a negative number, without a problem and without creating a
rule. This scenario is tested by `RulesSubsystem_UnimplementedRules_OptionsOfEveryKind_AreAcceptedWithoutRule`.

**RulesSubsystem_ImplementedRules_InvalidOptionValue_IsReportedWithOptionName**: For each option of
`line-length`, `empty-lines`, and `new-lines`, a value of the wrong kind or out of range gives no rule and one
problem that names the option. This scenario is tested by
`RulesSubsystem_ImplementedRules_InvalidOptionValue_IsReportedWithOptionName`.

**RulesSubsystem_ImplementedRulesWithoutOptions_AnyOption_IsReported**: `trailing-spaces` and
`new-line-at-end-of-file` report any option as unknown and create no rule. This scenario is tested by
`RulesSubsystem_ImplementedRulesWithoutOptions_AnyOption_IsReported`.
