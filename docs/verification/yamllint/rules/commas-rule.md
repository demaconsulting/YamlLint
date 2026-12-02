### CommasRule

#### Verification Approach

`CommasRule` is verified with unit tests in `CommasRuleTests.cs`. The rule depends on `SourceDocument` (with its token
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
- By default no space before a comma and exactly one after it are accepted; spaces before a comma, fewer than one
  after it, and more than one after it are reported at the last space, at the next token, and at the last space, with
  the messages `too many spaces before comma`, `too few spaces after comma`, and `too many spaces after comma`.
- A comma that starts its line is reported as `too many spaces before comma`, whatever the limit, unless the check is
  off; a comma that ends its line is not reported.
- A comma before a closing bracket or brace is checked against it, and the commas of nested collections and of entries
  of every kind are checked.
- Each limit is set by its option, a gap equal to the limit is accepted, and -1 switches that check off without
  switching the others off.
- Each option accepts a whole number of at least -1 only, and every invalid or unknown option is reported together,
  naming the option.
- Line feed and carriage return line feed endings, a missing final line break, astral characters, and several
  documents give the expected findings.
- A syntax error does not stop the rule from checking the text before it, and a `null` document is rejected.
- The fix replaces a gap around a comma that is outside the limits by the allowed spaces, honors the options, moves a
  comma that starts its line to the end of the previous entry, and the rule states the fixability full.

#### Test Scenarios

**CommasRule_Check_SpacesBeforeComma_ReportsAtLastSpace**: By default, spaces before a comma are reported at the last
space. This scenario is tested by `CommasRule_Check_SpacesBeforeComma_ReportsAtLastSpace`.

**CommasRule_Check_NoSpaceAfterComma_ReportsAtNextToken**: By default, a comma without a space after it is reported at
the next entry. This scenario is tested by `CommasRule_Check_NoSpaceAfterComma_ReportsAtNextToken`.

**CommasRule_Check_SpacesAfterComma_ReportsAtLastSpace**: By default, more than one space after a comma is reported at
the last space. This scenario is tested by `CommasRule_Check_SpacesAfterComma_ReportsAtLastSpace`.

**CommasRule_Check_BeforeAndAfter_ReportsBothInOrder**: The spaces before and after a comma are both reported, in
column order, and a comma before a closing bracket is checked against the bracket. This scenario is tested by
`CommasRule_Check_BeforeAndAfter_ReportsBothInOrder`.

**CommasRule_Check_NeighborOnAnotherLine_ReportsNothing**: Nothing is reported when the neighbor of the comma is on
another line. This scenario is tested by `CommasRule_Check_NeighborOnAnotherLine_ReportsNothing`.

**CommasRule_Check_CommaStartsLine_ReportsTooManySpacesBefore**: A comma that starts its line is reported as too many
spaces before it, at the last character before the comma and never before column 1, whatever the limit is. This
scenario is tested by `CommasRule_Check_CommaStartsLine_ReportsTooManySpacesBefore`.

**CommasRule_Check_CommaStartsLineAndLimitMinusOne_ReportsNothing**: A comma that starts its line is not reported when
the check before commas is off. This scenario is tested by
`CommasRule_Check_CommaStartsLineAndLimitMinusOne_ReportsNothing`.

**CommasRule_Check_NestedCollections_ChecksEveryComma**: The commas of nested collections and of every kind of entry
are checked. This scenario is tested by `CommasRule_Check_NestedCollections_ChecksEveryComma`.

**CommasRule_Check_Compliant_ReportsNothing**: Text that complies, with or without commas, is not reported. This
scenario is tested by `CommasRule_Check_Compliant_ReportsNothing`.

**CommasRule_Check_MaxSpacesBefore_SetsTheLimit**: The limit before a comma: the option sets it, and a gap equal to it
is accepted. This scenario is tested by `CommasRule_Check_MaxSpacesBefore_SetsTheLimit`.

**CommasRule_Check_MinSpacesAfter_SetsTheLimit**: The lower limit after a comma: the option sets it, and a gap equal
to it is accepted. This scenario is tested by `CommasRule_Check_MinSpacesAfter_SetsTheLimit`.

**CommasRule_Check_MaxSpacesAfter_SetsTheLimit**: The upper limit after a comma: the option sets it, and a gap equal
to it is accepted. This scenario is tested by `CommasRule_Check_MaxSpacesAfter_SetsTheLimit`.

**CommasRule_Check_MinusOne_SwitchesOffOnlyThatCheck**: -1 switches off one check and leaves the others on. This
scenario is tested by `CommasRule_Check_MinusOne_SwitchesOffOnlyThatCheck`.

**CommasRule_Check_AllMinusOne_ReportsNothing**: -1 for every option reports nothing. This scenario is tested by
`CommasRule_Check_AllMinusOne_ReportsNothing`.

**CommasRule_Check_CrlfAndLf_GiveSameFindings**: Carriage return line feed endings give the same findings as line feed
endings. This scenario is tested by `CommasRule_Check_CrlfAndLf_GiveSameFindings`.

**CommasRule_Check_NoFinalLineBreak_ReportsLikeWithOne**: A text without a final line break is checked like one with
it. This scenario is tested by `CommasRule_Check_NoFinalLineBreak_ReportsLikeWithOne`.

**CommasRule_Check_AstralCharacterBeforeComma_ReportsCodePointColumn**: The columns count code points, so that
characters outside the Basic Multilingual Plane do not shift a finding. This scenario is tested by
`CommasRule_Check_AstralCharacterBeforeComma_ReportsCodePointColumn`.

**CommasRule_Check_SeveralDocuments_ChecksEachOne**: Every document of a stream is checked. This scenario is tested by
`CommasRule_Check_SeveralDocuments_ChecksEachOne`.

**CommasRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError**: A syntax error does not stop the rule from
checking the text before the error. This scenario is tested by
`CommasRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError`.

**CommasRule_Check_FailureBeforeContent_ReportsNothing**: A failure before any token was settled leaves nothing to
check and does not throw. This scenario is tested by `CommasRule_Check_FailureBeforeContent_ReportsNothing`.

**CommasRule_Create_NoOptions_CreatesRuleWithId**: The option defaults are accepted and the rule has its identifier.
This scenario is tested by `CommasRule_Create_NoOptions_CreatesRuleWithId`.

**CommasRule_Check_NoOptions_UsesDefaultLimits**: The defaults are 0 before a comma and exactly 1 after it. This
scenario is tested by `CommasRule_Check_NoOptions_UsesDefaultLimits`.

**CommasRule_Create_LimitOfWrongKind_ReportsOptionProblem**: A value of the wrong kind is reported with the option
name and no rule is created. This scenario is tested by `CommasRule_Create_LimitOfWrongKind_ReportsOptionProblem`.

**CommasRule_Create_LimitRange_RejectsBelowMinusOne**: A limit below -1 is rejected and -1 and larger limits are
accepted. This scenario is tested by `CommasRule_Create_LimitRange_RejectsBelowMinusOne`.

**CommasRule_Create_UnknownAndInvalidOptions_AreReportedTogether**: An unknown option is reported together with an
invalid one. This scenario is tested by `CommasRule_Create_UnknownAndInvalidOptions_AreReportedTogether`.

**CommasRule_Check_NullDocument_ThrowsArgumentNullException**: A null document is rejected when the rule is called,
not when the findings are read. This scenario is tested by
`CommasRule_Check_NullDocument_ThrowsArgumentNullException`.

**CommasRule_Analyze_GapOutsideTheLimits_ReplacesTheGapByTheAllowedSpaces**: A gap outside the limits has one fix that
replaces it by the allowed spaces, a text without a problem has none, and surrogate pairs in the entries do not shift
the edits. This scenario is tested by `CommasRule_Analyze_GapOutsideTheLimits_ReplacesTheGapByTheAllowedSpaces`,
`CommasRule_Analyze_NothingToFix_ReturnsNoFixes`, `CommasRule_Analyze_SurrogatePairEntries_UseUtf16Offsets`, and
`CommasRule_Fix_Spacing_IsRepaired`.

**CommasRule_Analyze_Options_SetTheTargetGaps**: The options decide the widths that the fix produces. This scenario is
tested by `CommasRule_Analyze_Options_SetTheTargetGaps` and `CommasRule_Fix_Options_AreHonored`.

**CommasRule_Analyze_CommaStartsLine_MovesToTheEndOfThePreviousEntry**: A comma that starts its line moves to the end of
the previous entry, in front of a comment that follows it, and when the limit before the comma is off only the gap after
it is fixed. This scenario is tested by `CommasRule_Analyze_CommaStartsLine_MovesToTheEndOfThePreviousEntry`,
`CommasRule_Analyze_CommaStartsLineWithComment_StaysBeforeTheComment`, and
`CommasRule_Analyze_CommaStartsLineAndBeforeOff_OnlyTheGapAfterIsChecked`.

**CommasRule_Analyze_TrailingCommaBeforeClosingToken_IsDeleted**: A comma that touches the closing bracket or brace is
deleted, and a comma before an entry gets the missing space. This scenario is tested by
`CommasRule_Analyze_TrailingCommaBeforeClosingToken_IsDeleted`,
`CommasRule_Analyze_CommaBeforeAnEntry_GetsTheMissingSpace`, `CommasRule_Fix_Spacing_IsRepaired`, and
`FixStability_TrailingCommaInFlowCollection_ConvergesAndStays`.

**CommasRule_Analyze_Contract_PhaseRelaxationAndNullArguments**: The fixes are in the layout phase without a data
relaxation, the descriptor states the fixability full, and a null document or context is rejected by the call. This
scenario is tested by `CommasRule_Analyze_Contract_PhaseRelaxationAndNullArguments`.
