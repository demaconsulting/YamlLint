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

#### Test Scenarios

**BracesRule_Create_NoOptions_CreatesRuleWithId**: The rule has its identifier and is created without options. This
scenario is tested by `BracesRule_Create_NoOptions_CreatesRuleWithId`.

**BracesRule_Check_Messages_NameTheBraces**: Each message of the rule has the words for braces. This scenario is
tested by `BracesRule_Check_Messages_NameTheBraces`.

**BracesRule_Check_OtherCollections_AreNotChecked**: The rule neither checks nor forbids flow sequences. This scenario
is tested by `BracesRule_Check_OtherCollections_AreNotChecked`.
