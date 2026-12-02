### CommentsRule

#### Verification Approach

`CommentsRule` is verified with unit tests in `CommentsRuleTests.cs`. The rule depends on `SourceDocument` (with its
token view and its comments) and `OptionReader`, which are real in the tests, so no mocking is used. The tests build
documents with the `Yaml` helper where line endings and a missing final line feed matter, create the rule through its
descriptor, and assert on the findings. The expected findings are the output of yamllint 1.38 for the same texts,
which was compared with the tool on those texts and on generated variants of the YAML files of the repository, with
the default options and with other option values; the one known difference, a comment on the last line of a text
without a final line break, is pinned by a test of its own. Directive comments are applied by the linting engine and
are verified in its tests.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- By default a comment whose number signs are followed by anything but a space or the end of the line is reported at
  the first character after the number signs as `missing starting space in comment`, and a comment with only number
  signs, or with a space after them, is not.
- A shebang at the first column of the first line is not reported by default, is reported anywhere else, and is
  reported when `ignore-shebangs` is off.
- The starting space is not required when `require-starting-space` is off.
- A comment that follows content on its line by fewer spaces than `min-spaces-from-content` is reported at its number
  sign as `too few spaces before comment: expected N`, for content of every kind, in block and flow context, and after
  document markers and directives; a gap equal to the minimum is accepted, and -1 switches the check off.
- A comment on a line of its own, a number sign inside a scalar, and a comment in the header of a block scalar are not
  checked for the spaces before them, and the last two are not comments.
- A comment after a block scalar is checked for its starting space.
- Each option accepts only its own kind of value, the minimum accepts a whole number of at least -1 only, and every
  invalid or unknown option is reported together, naming the option.
- Line feed and carriage return line feed endings, a missing final line break, astral characters, and several
  documents give the expected findings.
- A syntax error does not stop the rule from checking the comments before it, and a `null` document is rejected.
- The fix inserts the missing space after the number signs and the missing spaces before an inline comment, honors the
  options, and the rule states the fixability full.

#### Test Scenarios

**CommentsRule_Check_MissingStartingSpace_ReportsAfterTheNumberSigns**: A comment whose number signs are not followed
by a space is reported at the first character after the number signs. This scenario is tested by
`CommentsRule_Check_MissingStartingSpace_ReportsAfterTheNumberSigns`.

**CommentsRule_Check_StartingSpaceOrNothing_ReportsNothing**: A comment that is empty, or whose number signs are
followed by a space, is not reported. This scenario is tested by
`CommentsRule_Check_StartingSpaceOrNothing_ReportsNothing`.

**CommentsRule_Check_ShebangOnFirstLine_IsIgnoredByDefault**: A shebang at the first column of the first line is not
reported by default. This scenario is tested by `CommentsRule_Check_ShebangOnFirstLine_IsIgnoredByDefault`.

**CommentsRule_Check_ShebangElsewhere_IsReported**: A number sign and an exclamation mark are reported anywhere but at
the first column of the first line. This scenario is tested by `CommentsRule_Check_ShebangElsewhere_IsReported`.

**CommentsRule_Check_IgnoreShebangsOff_ReportsShebang**: A shebang is reported when the option that ignores it is off.
This scenario is tested by `CommentsRule_Check_IgnoreShebangsOff_ReportsShebang`.

**CommentsRule_Check_RequireStartingSpaceOff_DoesNotRequireTheSpace**: The starting space is not required when the
option is off, and the spaces before an inline comment are still checked. This scenario is tested by
`CommentsRule_Check_RequireStartingSpaceOff_DoesNotRequireTheSpace`.

**CommentsRule_Check_InlineCommentTooClose_ReportsAtTheNumberSign**: A comment that follows content by fewer spaces
than the minimum is reported at the number sign. This scenario is tested by
`CommentsRule_Check_InlineCommentTooClose_ReportsAtTheNumberSign`.

**CommentsRule_Check_InlineCommentFarEnough_ReportsNothing**: An inline comment at the required distance, and the text
that only looks like an inline comment, are not reported. This scenario is tested by
`CommentsRule_Check_InlineCommentFarEnough_ReportsNothing`.

**CommentsRule_Check_MinSpacesFromContent_SetsTheMinimum**: The minimum number of spaces: the option sets it, a gap
equal to it is accepted, and -1 switches the check off. This scenario is tested by
`CommentsRule_Check_MinSpacesFromContent_SetsTheMinimum`.

**CommentsRule_Check_CommentOnItsOwnLine_HasNoSpacesBeforeIt**: A comment on a line of its own is not checked for the
spaces before it, whatever the minimum is. This scenario is tested by
`CommentsRule_Check_CommentOnItsOwnLine_HasNoSpacesBeforeIt`.

**CommentsRule_Check_NumberSignInScalar_IsNotAComment**: A number sign inside a scalar is not a comment, and a comment
in the header of a block scalar is not a comment of the document. This scenario is tested by
`CommentsRule_Check_NumberSignInScalar_IsNotAComment`.

**CommentsRule_Check_CommentAfterBlockScalar_ChecksTheStartingSpace**: A comment after a block scalar is checked like
any other comment. This scenario is tested by `CommentsRule_Check_CommentAfterBlockScalar_ChecksTheStartingSpace`.

**CommentsRule_Check_BothViolations_ReportsSpacesBeforeThenStartingSpace**: Both findings of one comment are reported,
the spaces before it first. This scenario is tested by
`CommentsRule_Check_BothViolations_ReportsSpacesBeforeThenStartingSpace`.

**CommentsRule_Check_SeveralComments_ReportsEachInTextOrder**: Comments in every part of a document are found, and
reported in text order. This scenario is tested by `CommentsRule_Check_SeveralComments_ReportsEachInTextOrder`.

**CommentsRule_Check_SeveralDocuments_ChecksEachOne**: Every document of a stream is checked. This scenario is tested
by `CommentsRule_Check_SeveralDocuments_ChecksEachOne`.

**CommentsRule_Check_CrlfAndLf_GiveSameFindings**: Carriage return line feed endings give the same findings as line
feed endings. This scenario is tested by `CommentsRule_Check_CrlfAndLf_GiveSameFindings`.

**CommentsRule_Check_TextWithoutComments_ReportsNothing**: Text that is empty, or has no comment, is not reported.
This scenario is tested by `CommentsRule_Check_TextWithoutComments_ReportsNothing`.

**CommentsRule_Check_InlineCommentOnLastLineWithoutLineBreak_IsChecked**: A comment on the last line of a text without
a final line break is checked like one with it. This differs from yamllint 1.38, which does not check an inline
comment on the last line then. This scenario is tested by
`CommentsRule_Check_InlineCommentOnLastLineWithoutLineBreak_IsChecked`.

**CommentsRule_Check_AstralCharacters_ReportCodePointColumns**: The columns count code points, so that characters
outside the Basic Multilingual Plane do not shift a finding. This scenario is tested by
`CommentsRule_Check_AstralCharacters_ReportCodePointColumns`.

**CommentsRule_Check_TextWithSyntaxError_ChecksCommentsBeforeTheError**: A syntax error does not stop the rule from
checking the comments before the error. This scenario is tested by
`CommentsRule_Check_TextWithSyntaxError_ChecksCommentsBeforeTheError`.

**CommentsRule_Check_FailureBeforeContent_ReportsNothing**: A failure before any token was settled leaves nothing to
check and does not throw. This scenario is tested by `CommentsRule_Check_FailureBeforeContent_ReportsNothing`.

**CommentsRule_Create_NoOptions_CreatesRuleWithId**: The option defaults are accepted and the rule has its identifier.
This scenario is tested by `CommentsRule_Create_NoOptions_CreatesRuleWithId`.

**CommentsRule_Check_NoOptions_UsesTheDefaults**: The defaults: the starting space is required, shebangs are ignored,
and two spaces are required before an inline comment. This scenario is tested by
`CommentsRule_Check_NoOptions_UsesTheDefaults`.

**CommentsRule_Create_OptionOfWrongKind_ReportsOptionProblem**: A value of the wrong kind is reported with the option
name and no rule is created. This scenario is tested by `CommentsRule_Create_OptionOfWrongKind_ReportsOptionProblem`.

**CommentsRule_Create_MinSpacesRange_RejectsBelowMinusOne**: The minimum below -1 is rejected and -1 and larger values
are accepted. This scenario is tested by `CommentsRule_Create_MinSpacesRange_RejectsBelowMinusOne`.

**CommentsRule_Create_UnknownAndInvalidOptions_AreReportedTogether**: An unknown option is reported together with an
invalid one. This scenario is tested by `CommentsRule_Create_UnknownAndInvalidOptions_AreReportedTogether`.

**CommentsRule_Check_NullDocument_ThrowsArgumentNullException**: A null document is rejected when the rule is called,
not when the findings are read. This scenario is tested by
`CommentsRule_Check_NullDocument_ThrowsArgumentNullException`.

**CommentsRule_Analyze_MissingStartingSpace_InsertsItAfterTheNumberSigns**: A comment without a space after its number
signs has one fix that inserts it, a compliant comment has none, a shebang is fixed only when it is not exempt, and a
surrogate pair before the comment does not shift the edit. This scenario is tested by
`CommentsRule_Analyze_MissingStartingSpace_InsertsItAfterTheNumberSigns`,
`CommentsRule_Analyze_Compliant_ReturnsNoFixes`, `CommentsRule_Analyze_Shebang_IsFixedOnlyWhenNotExempt`,
`CommentsRule_Analyze_SurrogatePairBeforeComment_UsesUtf16Offsets`, and `CommentsRule_Fix_Comments_AreRepaired`.

**CommentsRule_Analyze_MinSpacesFromContent_AddsExactlyTheMissingSpaces**: A comment that follows content too closely
gets exactly the missing spaces, and a comment on its own line has no distance fix. This scenario is tested by
`CommentsRule_Analyze_MinSpacesFromContent_AddsExactlyTheMissingSpaces` and
`CommentsRule_Analyze_OwnLineComment_HasNoDistanceFix`.

**CommentsRule_Analyze_BothProblemsInOneComment_HaveTwoFixes**: A comment with both problems has two fixes, and with
require-starting-space off no space is inserted after the signs. This scenario is tested by
`CommentsRule_Analyze_BothProblemsInOneComment_HaveTwoFixes`,
`CommentsRule_Analyze_RequireStartingSpaceOff_InsertsNoSpaceAfterTheSigns`, and `CommentsRule_Fix_Options_AreHonored`.

**CommentsRule_Analyze_Contract_PhaseRelaxationAndNullArguments**: The fixes are in the layout phase without a data
relaxation, the descriptor states the fixability full, and a null document or context is rejected by the call. This
scenario is tested by `CommentsRule_Analyze_Contract_PhaseRelaxationAndNullArguments`.
