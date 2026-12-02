### BracketsRule

#### Verification Approach

`BracketsRule` is verified with unit tests in `BracketsRuleTests.cs`. The class derives from
`FlowCollectionRuleTests`, so it also runs the tests of the algorithm and the options for this rule (see the
verification of `FlowCollectionRule`); the tests in the class itself cover what is specific to the rule: its
identifier, the words of its messages, and that it leaves the other kind of collection alone. The rule depends on
`FlowCollectionRule`, `SourceDocument`, `TokenSpacing`, and `OptionReader`, which are real in the tests, so no mocking
is used. The expected findings are the output of yamllint 1.38 for the same texts.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- The rule is created through its descriptor with the identifier `brackets`, and without options.
- The messages are the ones of yamllint for `brackets`: the forbidden collection, too many and too few spaces inside,
  and too many and too few spaces inside an empty collection.
- The rule neither checks nor forbids flow mappings.
- All the tests of the shared algorithm pass for this rule.
- The fix changes only the spaces inside brackets, a forbidden flow sequence is reported without a fix, and the rule
  states the fixability partial.

#### Test Scenarios

**BracketsRule_Create_NoOptions_CreatesRuleWithId**: The rule has its identifier and is created without options. This
scenario is tested by `BracketsRule_Create_NoOptions_CreatesRuleWithId`.

**BracketsRule_Check_ForbiddenMessage_NamesTheFlowSequence**: A flow sequence that the option `forbid` forbids is
reported with the message `forbidden flow sequence`. This scenario is tested by
`BracketsRule_Check_ForbiddenMessage_NamesTheFlowSequence`.

**BracketsRule_Check_TooManyMessage_NamesTheBrackets**: Too many spaces inside a collection are reported with the
message `too many spaces inside brackets`. This scenario is tested by
`BracketsRule_Check_TooManyMessage_NamesTheBrackets`.

**BracketsRule_Check_TooFewMessage_NamesTheBrackets**: Too few spaces inside a collection are reported with the message
`too few spaces inside brackets`. This scenario is tested by `BracketsRule_Check_TooFewMessage_NamesTheBrackets`.

**BracketsRule_Check_TooManyEmptyMessage_NamesTheEmptyBrackets**: Too many spaces inside an empty collection are
reported with the message `too many spaces inside empty brackets`. This scenario is tested by
`BracketsRule_Check_TooManyEmptyMessage_NamesTheEmptyBrackets`.

**BracketsRule_Check_TooFewEmptyMessage_NamesTheEmptyBrackets**: Too few spaces inside an empty collection are reported
with the message `too few spaces inside empty brackets`. This scenario is tested by
`BracketsRule_Check_TooFewEmptyMessage_NamesTheEmptyBrackets`.

**BracketsRule_Check_OtherCollections_AreNotChecked**: The rule neither checks nor forbids flow mappings. This
scenario is tested by `BracketsRule_Check_OtherCollections_AreNotChecked`.

**BracketsRule_Fix_SpacesInsideBracketsOnly_OnlyBracketsAreChanged**: A text with spaces inside braces and brackets is
fixed only inside the brackets. This scenario is tested by
`BracketsRule_Fix_SpacesInsideBracketsOnly_OnlyBracketsAreChanged`.

**BracketsRule_Fix_ForbiddenFlowSequence_IsReportedWithoutFix**: A forbidden flow sequence is reported without a fix.
This scenario is tested by `BracketsRule_Fix_ForbiddenFlowSequence_IsReportedWithoutFix`.

**BracketsRule_Fix_Fixability_IsPartial**: The descriptor states the fixability partial. This scenario is tested by
`BracketsRule_Fix_Fixability_IsPartial`.
