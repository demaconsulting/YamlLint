### HyphensRule

#### Verification Approach

`HyphensRule` is verified with unit tests in `HyphensRuleTests.cs`. The rule depends on `SourceDocument` (with its
token view), `TokenSpacing`, and `OptionReader`, which are real in the tests, so no mocking is used. The tests build
documents with the `Yaml` helper where line endings and a missing final line feed matter, create the rule through its
descriptor, and assert on the findings. The expected findings are the output of yamllint 1.38 for the same texts,
which was compared with the tool on those texts and on generated variants of the YAML files of the repository, with
the default options and with several other limits. Directive comments are applied by the linting engine and are
verified in its tests.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- By default one space after a hyphen is accepted, and more are reported at the last space as `too many spaces after
  hyphen`.
- The spaces are counted up to the content of the entry, including a nested hyphen or a key.
- A hyphen whose content is on another line, a hyphen that ends the text, and a hyphen that is not a list entry are
  not reported.
- The limit is set by `max-spaces-after`, a gap equal to the limit is accepted, and -1 switches the check off.
- The option accepts a whole number of at least -1 only, and every invalid or unknown option is reported together,
  naming the option.
- Line feed and carriage return line feed endings, a missing final line break, astral characters, and several
  documents give the expected findings.
- A syntax error does not stop the rule from checking the text before it, and a `null` document is rejected.
- The fix replaces a gap after a hyphen that is too wide by the allowed spaces, honors the option, moves the lines of a
  block collection behind the hyphen, leaves a hyphen alone that would stop being a marker, and the rule states the
  fixability full.

#### Test Scenarios

**HyphensRule_Check_SpacesAfterHyphen_ReportsAtLastSpace**: By default, more than one space after a hyphen is reported
at the last space. This scenario is tested by `HyphensRule_Check_SpacesAfterHyphen_ReportsAtLastSpace`.

**HyphensRule_Check_SeveralEntries_ReportsEachEntryOverTheLimit**: Every entry of a list is checked. This scenario is
tested by `HyphensRule_Check_SeveralEntries_ReportsEachEntryOverTheLimit`.

**HyphensRule_Check_NestedContent_CountsSpacesUpToTheContent**: The spaces are counted up to a nested hyphen or a key.
This scenario is tested by `HyphensRule_Check_NestedContent_CountsSpacesUpToTheContent`.

**HyphensRule_Check_ContentOnAnotherLine_ReportsNothing**: Nothing is reported when the content of the entry is on
another line. This scenario is tested by `HyphensRule_Check_ContentOnAnotherLine_ReportsNothing`.

**HyphensRule_Check_HyphenThatIsNotAnEntry_ReportsNothing**: Hyphens that are not list entries are not checked. This
scenario is tested by `HyphensRule_Check_HyphenThatIsNotAnEntry_ReportsNothing`.

**HyphensRule_Check_Compliant_ReportsNothing**: Text that complies is not reported. This scenario is tested by
`HyphensRule_Check_Compliant_ReportsNothing`.

**HyphensRule_Check_MaxSpacesAfter_SetsTheLimit**: The limit: the option sets it, and a gap equal to it is accepted.
This scenario is tested by `HyphensRule_Check_MaxSpacesAfter_SetsTheLimit`.

**HyphensRule_Check_MinusOne_SwitchesOffTheCheck**: -1 switches the check off. This scenario is tested by
`HyphensRule_Check_MinusOne_SwitchesOffTheCheck`.

**HyphensRule_Check_CrlfAndLf_GiveSameFindings**: Carriage return line feed endings give the same findings as line
feed endings. This scenario is tested by `HyphensRule_Check_CrlfAndLf_GiveSameFindings`.

**HyphensRule_Check_NoFinalLineBreak_ReportsLikeWithOne**: A text without a final line break is checked like one with
it. This scenario is tested by `HyphensRule_Check_NoFinalLineBreak_ReportsLikeWithOne`.

**HyphensRule_Check_AstralCharacterInEarlierEntry_ReportsCodePointColumn**: The columns count code points, so that
characters outside the Basic Multilingual Plane do not shift a finding. This scenario is tested by
`HyphensRule_Check_AstralCharacterInEarlierEntry_ReportsCodePointColumn`.

**HyphensRule_Check_SeveralDocuments_ChecksEachOne**: Every document of a stream is checked. This scenario is tested
by `HyphensRule_Check_SeveralDocuments_ChecksEachOne`.

**HyphensRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError**: A syntax error does not stop the rule from
checking the text before the error. This scenario is tested by
`HyphensRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError`.

**HyphensRule_Check_FailureBeforeContent_ReportsNothing**: A failure before any token was settled leaves nothing to
check and does not throw. This scenario is tested by `HyphensRule_Check_FailureBeforeContent_ReportsNothing`.

**HyphensRule_Create_NoOptions_CreatesRuleWithId**: The option defaults are accepted and the rule has its identifier.
This scenario is tested by `HyphensRule_Create_NoOptions_CreatesRuleWithId`.

**HyphensRule_Check_NoOptions_UsesDefaultLimit**: The default limit is one space. This scenario is tested by
`HyphensRule_Check_NoOptions_UsesDefaultLimit`.

**HyphensRule_Create_LimitOfWrongKind_ReportsOptionProblem**: A value of the wrong kind is reported with the option
name and no rule is created. This scenario is tested by `HyphensRule_Create_LimitOfWrongKind_ReportsOptionProblem`.

**HyphensRule_Create_LimitRange_RejectsBelowMinusOne**: A limit below -1 is rejected and -1 and larger limits are
accepted. This scenario is tested by `HyphensRule_Create_LimitRange_RejectsBelowMinusOne`.

**HyphensRule_Create_UnknownAndInvalidOptions_AreReportedTogether**: An unknown option is reported together with an
invalid one. This scenario is tested by `HyphensRule_Create_UnknownAndInvalidOptions_AreReportedTogether`.

**HyphensRule_Check_NullDocument_ThrowsArgumentNullException**: A null document is rejected when the rule is called,
not when the findings are read. This scenario is tested by
`HyphensRule_Check_NullDocument_ThrowsArgumentNullException`.

**HyphensRule_Analyze_TooManySpaces_ReplacesTheGapByTheAllowedSpaces**: A gap that is too wide has one fix that replaces
it by the allowed spaces, only a gap above the limit is fixed, a text without a problem has no fix, and the option
decides the width. This scenario is tested by `HyphensRule_Analyze_TooManySpaces_ReplacesTheGapByTheAllowedSpaces`,
`HyphensRule_Analyze_MaxBoundary_FixesOnlyAboveTheLimit`, `HyphensRule_Analyze_NothingToFix_ReturnsNoFixes`,
`HyphensRule_Fix_Spacing_IsRepaired`, and `HyphensRule_Fix_Option_IsHonored`.

**HyphensRule_Analyze_BlockCollectionBehindHyphen_IsReindented**: A block collection behind the hyphen moves with it by
the size of the shrink, and the lines after a scalar behind the hyphen do not move. This scenario is tested by
`HyphensRule_Analyze_BlockCollectionBehindHyphen_IsReindented`,
`HyphensRule_Analyze_OptionWithBlockCollection_ReindentsByTheSizeOfTheShrink`, and
`HyphensRule_Analyze_ScalarBehindHyphen_DoesNotReindentFollowingLines`.

**HyphensRule_Fix_NoSpaceAllowed_IsRefused**: With no space allowed the fix is refused and the problem stays. This
scenario is tested by `HyphensRule_Fix_NoSpaceAllowed_IsRefused`.

**HyphensRule_Analyze_Contract_PhaseRelaxationAndNullArguments**: The fixes are in the layout phase without a data
relaxation, the descriptor states the fixability full, and a null document or context is rejected by the call. This
scenario is tested by `HyphensRule_Analyze_Contract_PhaseRelaxationAndNullArguments`.
