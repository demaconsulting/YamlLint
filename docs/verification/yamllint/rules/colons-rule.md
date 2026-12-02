### ColonsRule

#### Verification Approach

`ColonsRule` is verified with unit tests in `ColonsRuleTests.cs`. The rule depends on `SourceDocument` (with its token
view), `TokenSpacing`, and `OptionReader`, which are real in the tests, so no mocking is used. The tests build
documents with the `Yaml` helper where line endings and a missing final line feed matter, create the rule through its
descriptor, and assert on the findings. The expected findings are the output of yamllint 1.38 for the same texts,
which was compared with the tool on those texts and on generated variants of the YAML files of the repository, with
the default options and with several other limits. Directive comments are applied by the linting engine and are
verified in its tests.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- By default one space after a colon is accepted, and more spaces after it, or any space before it, are reported at
  the last space with the messages `too many spaces after colon` and `too many spaces before colon`.
- The spaces after the question mark of an explicit key are reported as `too many spaces after question mark`.
- A neighbor on another line, such as a value on the next line or a comment after the colon, is not reported.
- Keys that are aliases, anchors, tags, quoted scalars, or flow collections, and values that are anchors, tags,
  aliases, or block scalars, are checked like plain ones, in block and flow context, except that the colon of an alias
  key that is separated from it by exactly one space is checked on neither side.
- Each limit is set by its option, a gap equal to the limit is accepted, and -1 switches that check off without
  switching the other off.
- Each option accepts a whole number of at least -1 only, and every invalid or unknown option is reported together,
  naming the option.
- Line feed and carriage return line feed endings, a missing final line break, astral characters, and several
  documents give the expected findings.
- A syntax error does not stop the rule from checking the text before it, and a `null` document is rejected.
- The fix replaces a gap that is too wide by the allowed number of spaces, honors the options, keeps one space before
  the colon of an alias key, moves the lines of a block collection behind a question mark or an explicit value colon,
  and the rule states the fixability full.

#### Test Scenarios

**ColonsRule_Check_SpacesBeforeColon_ReportsAtLastSpace**: By default, spaces before a colon are reported at the last
space. This scenario is tested by `ColonsRule_Check_SpacesBeforeColon_ReportsAtLastSpace`.

**ColonsRule_Check_SpacesAfterColon_ReportsAtLastSpace**: By default, more than one space after a colon is reported at
the last space. This scenario is tested by `ColonsRule_Check_SpacesAfterColon_ReportsAtLastSpace`.

**ColonsRule_Check_SpacesOnBothSides_ReportsBothInOrder**: Spaces before and after the same colon are both reported,
in column order. This scenario is tested by `ColonsRule_Check_SpacesOnBothSides_ReportsBothInOrder`.

**ColonsRule_Check_SpacesAfterQuestionMark_ReportsAtLastSpace**: Spaces after the question mark of an explicit key use
the same limit as the colon. This scenario is tested by `ColonsRule_Check_SpacesAfterQuestionMark_ReportsAtLastSpace`.

**ColonsRule_Check_ExplicitKeyAndValue_ReportsQuestionMarkAndColon**: The colon of an explicit key and its question
mark are both checked. This scenario is tested by `ColonsRule_Check_ExplicitKeyAndValue_ReportsQuestionMarkAndColon`.

**ColonsRule_Check_NeighborOnAnotherLine_ReportsNothing**: Nothing is reported when the neighbor of the colon is on
another line, and so is the indentation of a value indicator that follows a block scalar key. This scenario is tested by
`ColonsRule_Check_NeighborOnAnotherLine_ReportsNothing`.

**ColonsRule_Check_ValueOnNextLine_StillReportsSpacesBeforeColon**: The spaces before a colon are still reported when
the value is on the next line. This scenario is tested by
`ColonsRule_Check_ValueOnNextLine_StillReportsSpacesBeforeColon`.

**ColonsRule_Check_KeyKinds_AreCheckedLikePlainKeys**: Keys that are aliases, anchors, tags, quoted scalars, or flow
collections are checked like plain keys. This scenario is tested by `ColonsRule_Check_KeyKinds_AreCheckedLikePlainKeys`.

**ColonsRule_Check_ValueKinds_AreCheckedLikePlainValues**: Values that are anchors, tags, aliases, or block scalars are
checked like plain values. This scenario is tested by `ColonsRule_Check_ValueKinds_AreCheckedLikePlainValues`.

**ColonsRule_Check_FlowContext_IsCheckedLikeBlockContext**: The colons of flow mappings and of the mapping entries of
flow sequences are checked like those of block mappings. This scenario is tested by
`ColonsRule_Check_FlowContext_IsCheckedLikeBlockContext`.

**ColonsRule_Check_AliasKeyWithOneSpaceBeforeColon_ReportsNothing**: A colon that follows an alias key after exactly
one space is checked on neither side, also with the strictest limits, as in yamllint 1.38. This scenario is tested by
`ColonsRule_Check_AliasKeyWithOneSpaceBeforeColon_ReportsNothing`.

**ColonsRule_Check_AliasKeyWithOtherSpacing_IsStillChecked**: An alias key that is separated from its colon by two or
three spaces is checked as usual. This scenario is tested by `ColonsRule_Check_AliasKeyWithOtherSpacing_IsStillChecked`.

**ColonsRule_Check_Compliant_ReportsNothing**: A colon with no spaces, or one space after it, and text without colons
are not reported. This scenario is tested by `ColonsRule_Check_Compliant_ReportsNothing`.

**ColonsRule_Check_MaxSpacesBefore_SetsTheLimit**: The limit before a colon: the option sets it, and a gap equal to it
is accepted. This scenario is tested by `ColonsRule_Check_MaxSpacesBefore_SetsTheLimit`.

**ColonsRule_Check_MaxSpacesAfter_SetsTheLimit**: The limit after a colon: the option sets it, and a gap equal to it
is accepted. This scenario is tested by `ColonsRule_Check_MaxSpacesAfter_SetsTheLimit`.

**ColonsRule_Check_MaxSpacesAfter_AppliesToQuestionMark**: The limit after the colon also applies after the question
mark. This scenario is tested by `ColonsRule_Check_MaxSpacesAfter_AppliesToQuestionMark`.

**ColonsRule_Check_MaxSpacesBeforeMinusOne_SwitchesOffOnlyThatCheck**: -1 switches off the check before the colon and
leaves the check after it on. This scenario is tested by
`ColonsRule_Check_MaxSpacesBeforeMinusOne_SwitchesOffOnlyThatCheck`.

**ColonsRule_Check_MaxSpacesAfterMinusOne_SwitchesOffOnlyThatCheck**: -1 switches off the check after the colon and
the question mark and leaves the check before the colon on. This scenario is tested by
`ColonsRule_Check_MaxSpacesAfterMinusOne_SwitchesOffOnlyThatCheck`.

**ColonsRule_Check_BothMinusOne_ReportsNothing**: -1 for both options reports nothing. This scenario is tested by
`ColonsRule_Check_BothMinusOne_ReportsNothing`.

**ColonsRule_Check_CrlfAndLf_GiveSameFindings**: Carriage return line feed endings give the same findings as line feed
endings. This scenario is tested by `ColonsRule_Check_CrlfAndLf_GiveSameFindings`.

**ColonsRule_Check_NoFinalLineBreak_ReportsLikeWithOne**: A text without a final line break is checked like one with
it. This scenario is tested by `ColonsRule_Check_NoFinalLineBreak_ReportsLikeWithOne`.

**ColonsRule_Check_AstralCharacterBeforeColon_ReportsCodePointColumn**: The columns count code points, so that
characters outside the Basic Multilingual Plane do not shift a finding. This scenario is tested by
`ColonsRule_Check_AstralCharacterBeforeColon_ReportsCodePointColumn`.

**ColonsRule_Check_SeveralDocuments_ChecksEachOne**: Every document of a stream is checked. This scenario is tested by
`ColonsRule_Check_SeveralDocuments_ChecksEachOne`.

**ColonsRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError**: A syntax error does not stop the rule from
checking the text before the error. This scenario is tested by
`ColonsRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError`.

**ColonsRule_Check_FailureBeforeContent_ReportsNothing**: A failure before any token was settled leaves nothing to
check and does not throw. This scenario is tested by `ColonsRule_Check_FailureBeforeContent_ReportsNothing`.

**ColonsRule_Create_NoOptions_CreatesRuleWithId**: The option defaults are accepted and the rule has its identifier.
This scenario is tested by `ColonsRule_Create_NoOptions_CreatesRuleWithId`.

**ColonsRule_Check_NoOptions_UsesDefaultLimits**: The defaults are 0 before and 1 after the colon. This scenario is
tested by `ColonsRule_Check_NoOptions_UsesDefaultLimits`.

**ColonsRule_Create_LimitOfWrongKind_ReportsOptionProblem**: A value of the wrong kind is reported with the option
name and no rule is created. This scenario is tested by `ColonsRule_Create_LimitOfWrongKind_ReportsOptionProblem`.

**ColonsRule_Create_LimitRange_RejectsBelowMinusOne**: A limit below -1 is rejected and -1 and larger limits are
accepted. This scenario is tested by `ColonsRule_Create_LimitRange_RejectsBelowMinusOne`.

**ColonsRule_Create_UnknownAndInvalidOptions_AreReportedTogether**: An unknown option is reported together with an
invalid one. This scenario is tested by `ColonsRule_Create_UnknownAndInvalidOptions_AreReportedTogether`.

**ColonsRule_Check_NullDocument_ThrowsArgumentNullException**: A null document is rejected when the rule is called,
not when the findings are read. This scenario is tested by
`ColonsRule_Check_NullDocument_ThrowsArgumentNullException`.

**ColonsRule_Analyze_TooManySpaces_ReplacesTheGapByTheAllowedSpaces**: A gap that is too wide has one fix that replaces
it by the allowed spaces, gaps on both sides have one fix each, a text without a problem has no fix, and a surrogate
pair in the key does not shift the edit. This scenario is tested by
`ColonsRule_Analyze_TooManySpaces_ReplacesTheGapByTheAllowedSpaces`,
`ColonsRule_Analyze_GapsOnBothSides_HaveOneFixEach`, `ColonsRule_Analyze_NothingToFix_ReturnsNoFixes`,
`ColonsRule_Analyze_SurrogatePairKey_UsesUtf16Offsets`, and `ColonsRule_Fix_Spacing_IsRepaired`.

**ColonsRule_Analyze_Options_SetTheTargetGap**: The options max-spaces-before and max-spaces-after decide the width that
the fix produces. This scenario is tested by `ColonsRule_Analyze_Options_SetTheTargetGap` and
`ColonsRule_Fix_Options_AreHonored`.

**ColonsRule_Analyze_ExplicitKey_QuestionMarkGapIsFixedWithItsBlock**: The gap behind a question mark is fixed together
with the lines of the block collection that follows it, in one fix, and the lines behind an explicit value colon move
too. This scenario is tested by `ColonsRule_Analyze_ExplicitKey_QuestionMarkGapIsFixedWithItsBlock`,
`ColonsRule_Analyze_ExplicitKeyWithBlock_OneFixWithGapAndReindentEdits`, and
`ColonsRule_Fix_ExplicitValueWithBlockCollection_IsReindented`.

**ColonsRule_Analyze_AliasKey_SingleSpaceIsNotTouched**: The single space before the colon of an alias key stays, and a
wider gap is shortened to one space. This scenario is tested by `ColonsRule_Analyze_AliasKey_SingleSpaceIsNotTouched`
and `ColonsRule_Fix_AliasKeyWithWideGap_KeepsOneSpace`.

**ColonsRule_Analyze_Contract_PhaseRelaxationAndNullArguments**: The fixes are in the layout phase without a data
relaxation, the descriptor states the fixability full, and a null document or context is rejected by the call. This
scenario is tested by `ColonsRule_Analyze_Contract_PhaseRelaxationAndNullArguments`.
