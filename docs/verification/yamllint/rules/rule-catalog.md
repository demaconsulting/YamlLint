### RuleCatalog

#### Verification Approach

`RuleCatalog` is verified with unit tests in `RuleCatalogTests.cs`. The tests call the public lists and
predicates directly, and exercise creation through the overload that takes the descriptor list, with small rules
defined in the test file, so the tests do not depend on which rules are implemented. The units that the catalog
uses (`OptionReader` and `SourceDocument`) are real, as they are pure and documented dependencies. No mocking is
used.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- The catalog lists exactly the 23 documented yamllint rule names, in ordinal order, without duplicates.
- Every implemented rule name is known, unique, and in the descriptor list.
- Names are matched case-sensitively; `null` is neither known nor implemented.
- Creating a rule with valid options returns a rule with the requested identifier; invalid options return all
  problems and no rule; a known rule that is not implemented returns neither; an unknown name throws.
- The catalog reports the fixability of each implemented rule, none for any other name, and a fixability other than none
  exactly for the rules that can fix; exactly 9 rules are fully fixable, 13 partially, and 1 (`key-duplicates`) is
  report-only.
- The catalog reports the fix safety of each implemented rule: unsafe for `truthy`, `octal-values`, `float-values`, and
  `key-ordering`, and safe for every other rule and name; a rule with safe fixes declares no data relaxation.

#### Test Scenarios

**RuleCatalog_RuleIds_AllYamllintRules_ListsAll23InOrdinalOrder**: The list equals the 23 documented names, is in
ordinal order, and has no duplicates. This scenario is tested by
`RuleCatalog_RuleIds_AllYamllintRules_ListsAll23InOrdinalOrder`.

**RuleCatalog_ImplementedRuleIds_AreSubsetOfKnown**: Every implemented name is known and implemented, the list is
unique and ordered, and it matches the descriptor list. This scenario is tested by
`RuleCatalog_ImplementedRuleIds_AreSubsetOfKnown`.

**RuleCatalog_Lists_CastToMutableCollection_CannotChangeCatalog**: The known list and the implemented list are not
arrays, are read-only when cast to `IList<string>`, reject writes, and leave the catalog unchanged. This scenario is
tested by `RuleCatalog_Lists_CastToMutableCollection_CannotChangeCatalog`.

**RuleCatalog_Lists_ConcurrentReaders_SeeSameContent**: Many threads reading both lists at once see the same
content. This scenario is tested by `RuleCatalog_Lists_ConcurrentReaders_SeeSameContent`.

**RuleCatalog_IsKnown_Names_RecognizesOnlyYamllintRules**: Exact names are known; a name with other casing, an
underscore, an unknown name, and the empty text are not. This scenario is tested by
`RuleCatalog_IsKnown_Names_RecognizesOnlyYamllintRules`.

**RuleCatalog_IsKnown_NullName_ReturnsFalse**: `null` is neither known nor implemented. This scenario is tested by
`RuleCatalog_IsKnown_NullName_ReturnsFalse`.

**RuleCatalog_IsImplemented_UnknownName_ReturnsFalse**: A name that is not a rule is not implemented. This
scenario is tested by `RuleCatalog_IsImplemented_UnknownName_ReturnsFalse`.

**RuleCatalog_Create_ValidOptions_ReturnsRuleWithId**: A valid option creates a rule with the requested
identifier and no problems. This scenario is tested by `RuleCatalog_Create_ValidOptions_ReturnsRuleWithId`.

**RuleCatalog_Create_InvalidOption_ReportsProblem**: A value of the wrong kind and an unknown option are both
reported and no rule is created. This scenario is tested by `RuleCatalog_Create_InvalidOption_ReportsProblem`.

**RuleCatalog_Create_KnownButNotImplemented_AcceptsOptionsWithoutRule**: A known rule that no descriptor
implements is created with an arbitrary option and gives neither a rule nor a problem. This scenario is tested by
`RuleCatalog_Create_KnownButNotImplemented_AcceptsOptionsWithoutRule`.

**RuleCatalog_Create_UnknownName_ThrowsArgumentException**: An unknown name throws `ArgumentException` that names
the rule. This scenario is tested by `RuleCatalog_Create_UnknownName_ThrowsArgumentException`.

**RuleCatalog_Create_NullArguments_ThrowsArgumentNullException**: A `null` descriptor list, name, or options
throws `ArgumentNullException`. This scenario is tested by
`RuleCatalog_Create_NullArguments_ThrowsArgumentNullException`.

**RuleCreation_FromReader_NoProblems_BuildsRule**: A reader without problems gives a rule and no problems. This
scenario is tested by `RuleCreation_FromReader_NoProblems_BuildsRule`.

**RuleCreation_FromReader_Problems_FailsWithoutBuildingRule**: A reader with problems gives every problem and
no rule, and the rule factory is not called. This scenario is tested by
`RuleCreation_FromReader_Problems_FailsWithoutBuildingRule`.

**RuleCreation_Factories_InvalidArguments_Throw**: A failure without problems throws `ArgumentException`, and
`null` arguments throw `ArgumentNullException`. This scenario is tested by
`RuleCreation_Factories_InvalidArguments_Throw`.

**RuleCatalog_GetFixability_ImplementedRule_ReturnsItsFixability**: Each implemented rule gives the fixability that its
help states: none, partial, or full. This scenario is tested by
`RuleCatalog_GetFixability_ImplementedRule_ReturnsItsFixability`.

**RuleCatalog_GetFixability_UnknownOrNull_ReturnsNone**: A name that is not an exact rule identifier, a name in another
case, a name with a space, and `null` give none, and so does a rule that is known but not implemented. This scenario is
tested by `RuleCatalog_GetFixability_UnknownOrNull_ReturnsNone` and
`RuleCatalog_GetFixability_KnownButNotImplementedRule_ReturnsNone`.

**RuleCatalog_Descriptors_FixabilityMatchesTheFixableContractOfTheRule**: For every implemented descriptor, a fixability
other than none means that the rule implements the fixable contract, and the catalog agrees. This scenario is tested by
`RuleCatalog_Descriptors_FixabilityMatchesTheFixableContractOfTheRule`.

**RuleCatalog_GetFixability_ExactCounts_NineFullThirteenPartialOneNone**: Nine rules are fully fixable, thirteen are
partially fixable, and only `key-duplicates` has no fix. This scenario is tested by
`RuleCatalog_GetFixability_ExactCounts_NineFullThirteenPartialOneNone`.

**RuleCatalog_GetFixSafety_UnsafeRules_AreTheValueAndOrderRules**: Exactly `float-values`, `key-ordering`,
`octal-values`, and `truthy` are unsafe, each of them is fixable, and `key-duplicates`, an unknown name, and `null` are
safe. This scenario is tested by `RuleCatalog_GetFixSafety_UnsafeRules_AreTheValueAndOrderRules`.

**RuleCatalog_Descriptors_SafetyMatchesTheRuleAndSafeRulesHaveNoRelaxation**: For every fixable rule, the safety of the
descriptor is the safety of the rule, a safe rule declares no data relaxation, and an unsafe rule declares one. This
scenario is tested by `RuleCatalog_Descriptors_SafetyMatchesTheRuleAndSafeRulesHaveNoRelaxation`.
