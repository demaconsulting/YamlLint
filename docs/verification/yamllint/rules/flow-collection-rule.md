### FlowCollectionRule

#### Verification Approach

`FlowCollectionRule` is verified with unit tests in `FlowCollectionRuleTests.cs`. The class is abstract and its tests
run once for each of the two rules that derive from it, `BracesRule` (through `BracesRuleTests`) and `BracketsRule`
(through `BracketsRuleTests`), so every test is a test of both rules. The test texts are written for flow mappings,
and the rule for brackets is given the same texts with braces and brackets swapped. The rule depends on
`SourceDocument` (with its token view), `TokenSpacing`, and `OptionReader`, which are real in the tests, so no mocking
is used. The expected findings are the output of yamllint 1.38 for the same texts, which was compared with the tool on
those texts and on generated variants of the YAML files of the repository, with the default options and with 36 other
combinations of the options. Directive comments are applied by the linting engine and are verified in its tests.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- Spaces just inside the opening token or just before the closing token are reported at the last space as `too many
  spaces inside braces` or `too many spaces inside brackets`, and too few at the token after the gap, by default one
  space is too many.
- An empty collection has its own messages, and its limits are those of the other collections when its options are -1
  or not set, and its own otherwise.
- A collection of the other kind is not checked, inside or outside a collection of the kind of the rule, and
  collections of the same kind inside each other are all checked.
- A neighbor on another line is not reported, and the other side of the collection is still checked.
- With `forbid` set to `true` every collection is reported at the column after its opening token, with `non-empty`
  only those with content, and with `false` none; the closing token is still checked for spaces, and an empty
  collection is still checked for spaces with `non-empty`.
- Each limit is set by its option, a gap equal to the limit is accepted, and -1 switches that check off without
  switching the other off.
- The option `forbid` accepts `true`, `false`, and the word `non-empty` only, each limit accepts a whole number of at
  least -1 only, and every invalid or unknown option is reported together, naming the option.
- Line feed and carriage return line feed endings, a missing final line break, astral characters, and several
  documents give the expected findings.
- A syntax error does not stop the rule from checking the text before it, and a `null` document is rejected.
- The fix replaces a gap inside a flow collection by the allowed spaces where the tokens share a line, honors the
  options and the limits for an empty collection, reports a forbidden collection without a fix, and leaves collections
  of the other kind alone.

#### Test Scenarios

**FlowCollectionRule_Check_SpacesInside_ReportsAtLastSpace**: By default, spaces just inside the opening or closing
token are reported at the last space. This scenario is tested by
`FlowCollectionRule_Check_SpacesInside_ReportsAtLastSpace`.

**FlowCollectionRule_Check_SpacesOnBothSides_ReportsBothInOrder**: Spaces after the opening token and before the
closing token are both reported, in column order. This scenario is tested by
`FlowCollectionRule_Check_SpacesOnBothSides_ReportsBothInOrder`.

**FlowCollectionRule_Check_SpacesInsideEmpty_ReportsAtLastSpace**: By default, spaces inside an empty collection are
reported at the last space with the message for an empty collection. This scenario is tested by
`FlowCollectionRule_Check_SpacesInsideEmpty_ReportsAtLastSpace`.

**FlowCollectionRule_Check_NestedCollections_ChecksEachOfItsOwnKind**: Every collection of nested collections is
checked, and the other kind of collection is not. This scenario is tested by
`FlowCollectionRule_Check_NestedCollections_ChecksEachOfItsOwnKind`.

**FlowCollectionRule_Check_SameKindNested_ChecksEveryToken**: The opening and closing tokens of collections inside
collections of the same kind are all checked. This scenario is tested by
`FlowCollectionRule_Check_SameKindNested_ChecksEveryToken`.

**FlowCollectionRule_Check_Compliant_ReportsNothing**: Text with no spaces inside a collection, or with no collection
of the kind, is not reported. This scenario is tested by `FlowCollectionRule_Check_Compliant_ReportsNothing`.

**FlowCollectionRule_Check_NeighborOnAnotherLine_ReportsNothing**: Nothing is reported for the side of a collection
whose neighbor is on another line. This scenario is tested by
`FlowCollectionRule_Check_NeighborOnAnotherLine_ReportsNothing`.

**FlowCollectionRule_Check_OneSideOnAnotherLine_ChecksTheOtherSide**: The side of a collection that is on the same
line is still checked when the other side is on another line. This scenario is tested by
`FlowCollectionRule_Check_OneSideOnAnotherLine_ChecksTheOtherSide`.

**FlowCollectionRule_Check_ForbidTrue_ReportsEveryCollection**: With forbid on, every collection is reported at the
column after its opening token, and the opening token is not checked for spaces. This scenario is tested by
`FlowCollectionRule_Check_ForbidTrue_ReportsEveryCollection`.

**FlowCollectionRule_Check_ForbidTrue_StillChecksTheClosingToken**: With forbid on, the closing token is still checked
for spaces and the opening token is not. This scenario is tested by
`FlowCollectionRule_Check_ForbidTrue_StillChecksTheClosingToken`.

**FlowCollectionRule_Check_ForbidNonEmpty_ReportsOnlyCollectionsWithContent**: With forbid set to non-empty, only the
collections with content are reported. This scenario is tested by
`FlowCollectionRule_Check_ForbidNonEmpty_ReportsOnlyCollectionsWithContent`.

**FlowCollectionRule_Check_ForbidNonEmpty_EmptyCollectionIsChecked**: With forbid set to non-empty, an empty
collection is allowed but is still checked for spaces. This scenario is tested by
`FlowCollectionRule_Check_ForbidNonEmpty_EmptyCollectionIsChecked`.

**FlowCollectionRule_Check_ForbidFalse_ReportsNoCollection**: Forbid set to false reports no collection. This scenario
is tested by `FlowCollectionRule_Check_ForbidFalse_ReportsNoCollection`.

**FlowCollectionRule_Check_MaxSpacesInside_SetsTheLimit**: The upper limit inside a collection: the option sets it,
and a gap equal to it is accepted. This scenario is tested by `FlowCollectionRule_Check_MaxSpacesInside_SetsTheLimit`.

**FlowCollectionRule_Check_MinSpacesInside_SetsTheLimit**: The lower limit inside a collection: the option sets it,
and a gap equal to it is accepted. This scenario is tested by `FlowCollectionRule_Check_MinSpacesInside_SetsTheLimit`.

**FlowCollectionRule_Check_MinusOneInside_SwitchesOffThatCheck**: -1 switches off the upper and the lower limit inside
a collection, each on its own. This scenario is tested by
`FlowCollectionRule_Check_MinusOneInside_SwitchesOffThatCheck`.

**FlowCollectionRule_Check_EmptyOptionsNotSet_UseTheLimitsInside**: The options for an empty collection, when they are
-1 or not set, use the limits for a collection with content. This scenario is tested by
`FlowCollectionRule_Check_EmptyOptionsNotSet_UseTheLimitsInside`.

**FlowCollectionRule_Check_EmptyOptions_SetTheirOwnLimits**: The options for an empty collection set their own limits,
and a gap equal to a limit is accepted. This scenario is tested by
`FlowCollectionRule_Check_EmptyOptions_SetTheirOwnLimits`.

**FlowCollectionRule_Check_EmptyAndNonEmptyLimits_AreIndependent**: The limits for an empty collection do not change
the limits for a collection with content, and the other way round. This scenario is tested by
`FlowCollectionRule_Check_EmptyAndNonEmptyLimits_AreIndependent`.

**FlowCollectionRule_Check_MinusOneInsideAndEmptyNotSet_DoesNotCheckEmptyCollection**: When the upper limit inside is
-1, the empty collection is not checked unless it has its own limit. This scenario is tested by
`FlowCollectionRule_Check_MinusOneInsideAndEmptyNotSet_DoesNotCheckEmptyCollection`.

**FlowCollectionRule_Check_OneSpaceAllowed_AcceptsOneAndReportsTwo**: The limits of the relaxed preset: one space
inside is accepted and two are not. This scenario is tested by
`FlowCollectionRule_Check_OneSpaceAllowed_AcceptsOneAndReportsTwo`.

**FlowCollectionRule_Check_CrlfAndLf_GiveSameFindings**: Carriage return line feed endings give the same findings as
line feed endings. This scenario is tested by `FlowCollectionRule_Check_CrlfAndLf_GiveSameFindings`.

**FlowCollectionRule_Check_NoFinalLineBreak_ReportsLikeWithOne**: A text without a final line break is checked like
one with it. This scenario is tested by `FlowCollectionRule_Check_NoFinalLineBreak_ReportsLikeWithOne`.

**FlowCollectionRule_Check_AstralCharacterInside_ReportsCodePointColumn**: The columns count code points, so that
characters outside the Basic Multilingual Plane do not shift a finding. This scenario is tested by
`FlowCollectionRule_Check_AstralCharacterInside_ReportsCodePointColumn`.

**FlowCollectionRule_Check_SeveralDocuments_ChecksEachOne**: Every document of a stream is checked. This scenario is
tested by `FlowCollectionRule_Check_SeveralDocuments_ChecksEachOne`.

**FlowCollectionRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError**: A syntax error does not stop the rule
from checking the text before the error. This scenario is tested by
`FlowCollectionRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError`.

**FlowCollectionRule_Check_FailureBeforeContent_ReportsNothing**: A failure before any token was settled leaves
nothing to check and does not throw. This scenario is tested by
`FlowCollectionRule_Check_FailureBeforeContent_ReportsNothing`.

**FlowCollectionRule_Create_NoOptions_UsesDefaults**: The defaults forbid nothing, allow no space inside, and check an
empty collection like any other. This scenario is tested by `FlowCollectionRule_Create_NoOptions_UsesDefaults`.

**FlowCollectionRule_Create_ForbidValues_AreAccepted**: Forbid accepts true, false, and the word non-empty. This
scenario is tested by `FlowCollectionRule_Create_ForbidValues_AreAccepted`.

**FlowCollectionRule_Create_ForbidOfWrongValue_ReportsOptionProblem**: A value of forbid that is not true, false, or
non-empty is reported with the option name. This scenario is tested by
`FlowCollectionRule_Create_ForbidOfWrongValue_ReportsOptionProblem`.

**FlowCollectionRule_Create_LimitOfWrongKind_ReportsOptionProblem**: A limit of the wrong kind is reported with the
option name and no rule is created. This scenario is tested by
`FlowCollectionRule_Create_LimitOfWrongKind_ReportsOptionProblem`.

**FlowCollectionRule_Create_LimitRange_RejectsBelowMinusOne**: A limit below -1 is rejected and -1 and larger limits
are accepted. This scenario is tested by `FlowCollectionRule_Create_LimitRange_RejectsBelowMinusOne`.

**FlowCollectionRule_Create_UnknownAndInvalidOptions_AreReportedTogether**: An unknown option is reported together
with invalid ones, and the message lists the options that the rule has. This scenario is tested by
`FlowCollectionRule_Create_UnknownAndInvalidOptions_AreReportedTogether`.

**FlowCollectionRule_Check_NullDocument_ThrowsArgumentNullException**: A null document is rejected when the rule is
called, not when the findings are read. This scenario is tested by
`FlowCollectionRule_Check_NullDocument_ThrowsArgumentNullException`.

**FlowCollectionRule_Analyze_SpacesInside_AreDeletedByDefault**: By default the spaces inside a collection are deleted,
with one fix for each gap. This scenario is tested by `FlowCollectionRule_Analyze_SpacesInside_AreDeletedByDefault` and
`FlowCollectionRule_Fix_SpacesInside_AreRemoved`.

**FlowCollectionRule_Analyze_Options_SetTheTargetSpaces**: The options decide the width that the fix produces, and the
limits for an empty collection apply to a collection with nothing inside. This scenario is tested by
`FlowCollectionRule_Analyze_Options_SetTheTargetSpaces`,
`FlowCollectionRule_Analyze_EmptyCollection_UsesTheEmptyOptions`, and `FlowCollectionRule_Fix_Options_AreHonored`.

**FlowCollectionRule_Fix_SpacesBehindTrailingComma_RemoveTheCommaToo**: Spaces between a trailing comma and the closing
token are replaced together with the comma by the allowed spaces, the comma stays when one space is allowed, and a
trailing comma without spaces or before a line break is not a finding. This scenario is tested by
`FlowCollectionRule_Fix_SpacesBehindTrailingComma_RemoveTheCommaToo`,
`FlowCollectionRule_Fix_OneSpaceInsideAllowed_KeepsTheTrailingComma`, and
`FlowCollectionRule_Fix_TooManySpacesBehindTrailingCommaWithOneAllowed_KeepsOneSpaceAndTheComma`.

**FlowCollectionRule_Analyze_Forbidden_HasNoEdit**: A forbidden collection is reported without an edit, before the
findings about its spaces, and stays in the text. This scenario is tested by
`FlowCollectionRule_Analyze_Forbidden_HasNoEdit`,
`FlowCollectionRule_Analyze_ForbiddenWithSpaces_ReportsTheForbiddenFindingFirstWithoutEdit`, and
`FlowCollectionRule_Fix_Forbidden_StaysAndRemainsAsUnfixableProblem`.

**FlowCollectionRule_Analyze_MultiLineCollection_IsFixedOnlyWhereTheTokensShareALine**: A collection that spans lines is
fixed only where two tokens share a line, and a collection of the other kind inside it is not touched. This scenario is
tested by `FlowCollectionRule_Analyze_MultiLineCollection_IsFixedOnlyWhereTheTokensShareALine` and
`FlowCollectionRule_Analyze_OtherKindInside_IsNotTouched`.

**FlowCollectionRule_Analyze_Contract_PhaseRelaxationAndNullArguments**: The fixes are in the layout phase without a
data relaxation, and a null document or context is rejected by the call. This scenario is tested by
`FlowCollectionRule_Analyze_Contract_PhaseRelaxationAndNullArguments`.
