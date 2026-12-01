### BracesRule

#### Verification Approach

`BracesRule` is verified with unit tests in `BracesRuleTests.cs`. The class derives from `FlowCollectionRuleTests`, so
it also runs the tests of the algorithm and the options for this rule (see the verification of `FlowCollectionRule`);
the tests in the class itself cover what is specific to the rule: its identifier, the words of its messages, and that
it leaves the other kind of collection alone. The rule depends on `FlowCollectionRule`, `SourceDocument`,
`TokenSpacing`, and `OptionReader`, which are real in the tests, so no mocking is used. The expected findings are the
output of yamllint 1.38 for the same texts.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- The rule is created through its descriptor with the identifier `braces`, and without options.
- The messages are the ones of yamllint for `braces`: the forbidden collection, too many and too few spaces inside,
  and too many and too few spaces inside an empty collection.
- The rule neither checks nor forbids flow sequences.
- All the tests of the shared algorithm pass for this rule.
- The fix changes only the spaces inside braces, a forbidden flow mapping is reported without a fix, and the rule states
  the fixability partial.

#### Test Scenarios

**BracesRule_Create_NoOptions_CreatesRuleWithId**: The rule has its identifier and is created without options. This
scenario is tested by `BracesRule_Create_NoOptions_CreatesRuleWithId`.

**BracesRule_Check_ForbiddenMessage_NamesTheFlowMapping**: A flow mapping that the option `forbid` forbids is reported
with the message `forbidden flow mapping`. This scenario is tested by
`BracesRule_Check_ForbiddenMessage_NamesTheFlowMapping`.

**BracesRule_Check_TooManyMessage_NamesTheBraces**: Too many spaces inside a collection are reported with the message
`too many spaces inside braces`. This scenario is tested by `BracesRule_Check_TooManyMessage_NamesTheBraces`.

**BracesRule_Check_TooFewMessage_NamesTheBraces**: Too few spaces inside a collection are reported with the message
`too few spaces inside braces`. This scenario is tested by `BracesRule_Check_TooFewMessage_NamesTheBraces`.

**BracesRule_Check_TooManyEmptyMessage_NamesTheEmptyBraces**: Too many spaces inside an empty collection are reported
with the message `too many spaces inside empty braces`. This scenario is tested by
`BracesRule_Check_TooManyEmptyMessage_NamesTheEmptyBraces`.

**BracesRule_Check_TooFewEmptyMessage_NamesTheEmptyBraces**: Too few spaces inside an empty collection are reported
with the message `too few spaces inside empty braces`. This scenario is tested by
`BracesRule_Check_TooFewEmptyMessage_NamesTheEmptyBraces`.

**BracesRule_Check_OtherCollections_AreNotChecked**: The rule neither checks nor forbids flow sequences. This scenario
is tested by `BracesRule_Check_OtherCollections_AreNotChecked`.

**BracesRule_Fix_SpacesInsideBracesOnly_OnlyBracesAreChanged**: A text with spaces inside braces and brackets is fixed
only inside the braces. This scenario is tested by `BracesRule_Fix_SpacesInsideBracesOnly_OnlyBracesAreChanged`.

**BracesRule_Fix_ForbiddenFlowMapping_IsReportedWithoutFix**: A forbidden flow mapping is reported without a fix. This
scenario is tested by `BracesRule_Fix_ForbiddenFlowMapping_IsReportedWithoutFix`.

**BracesRule_Fix_Fixability_IsPartial**: The descriptor states the fixability partial. This scenario is tested by
`BracesRule_Fix_Fixability_IsPartial`.
