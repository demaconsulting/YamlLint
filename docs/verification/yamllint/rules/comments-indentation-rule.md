### CommentsIndentationRule

#### Verification Approach

`CommentsIndentationRule` is verified with unit tests in `CommentsIndentationRuleTests.cs`. The rule depends on
`SourceDocument` (with its token view, its comments, and its lines) and `OptionReader`, which are real in the tests,
so no mocking is used. The tests build documents with the `Yaml` helper where line endings and a missing final line
feed matter, create the rule through its descriptor, and assert on the findings. The expected findings are the output
of yamllint 1.38 for the same texts, which was compared with the tool on those texts and on generated variants of the
YAML files of the repository. Directive comments are applied by the linting engine and are verified in its tests.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- A comment on a line of its own that is indented neither like the content before it nor like the content after it is
  reported at its number sign as `comment not indented like content`, in block and flow context and in every document
  of a stream.
- A comment that is indented like the content before it or after it, a comment at the start or the end of a text, and
  a text without comments are not reported.
- A comment that follows content on its line is not checked and does not set the indentation for the comments after
  it.
- A comment that follows another comment on its own line has to be indented like that comment.
- The first comment after a block scalar is not checked, and the comments after it have to be indented like it; a
  number sign inside a scalar is not a comment.
- A comment at the end of a text without a final line break is compared with the column at which the text ends, as in
  yamllint.
- The rule has no options, and every option is reported together, naming it.
- Line feed and carriage return line feed endings, astral characters, and several documents give the expected
  findings.
- A syntax error does not stop the rule from checking the comments before it, and a `null` document is rejected.
- The fix indents a misindented comment like the nearer accepted content, the next content on a tie, follows the first
  of consecutive comments in one pass, adds the line break before a comment at the end of a text without one, and the
  rule states the fixability full.

#### Test Scenarios

**CommentsIndentationRule_Check_CommentNotIndentedLikeContent_ReportsAtTheNumberSign**: A comment that is not indented
like the content before or after it is reported at the number sign. This scenario is tested by
`CommentsIndentationRule_Check_CommentNotIndentedLikeContent_ReportsAtTheNumberSign`.

**CommentsIndentationRule_Check_CommentIndentedLikeContent_ReportsNothing**: A comment indented like the content
before it or after it is accepted. This scenario is tested by
`CommentsIndentationRule_Check_CommentIndentedLikeContent_ReportsNothing`.

**CommentsIndentationRule_Check_InlineComment_IsNotChecked**: A comment after content on the same line is not checked.
This scenario is tested by `CommentsIndentationRule_Check_InlineComment_IsNotChecked`.

**CommentsIndentationRule_Check_InlineCommentBeforeOwnLineComment_IsNotTheReference**: An inline comment does not set
the indentation that the next comment must follow. This scenario is tested by
`CommentsIndentationRule_Check_InlineCommentBeforeOwnLineComment_IsNotTheReference`.

**CommentsIndentationRule_Check_ConsecutiveComments_FollowTheFirst**: A comment after another comment on its own line
has to be indented like that comment. This scenario is tested by
`CommentsIndentationRule_Check_ConsecutiveComments_FollowTheFirst`.

**CommentsIndentationRule_Check_ConsecutiveComments_ReportsEachInTextOrder**: The positions of the findings of
consecutive comments. This scenario is tested by
`CommentsIndentationRule_Check_ConsecutiveComments_ReportsEachInTextOrder`.

**CommentsIndentationRule_Check_CommentAfterBlockScalar_IsExemptOnlyForTheFirst**: The first comment after a block
scalar is not checked, and the comments after it must be indented like it. This scenario is tested by
`CommentsIndentationRule_Check_CommentAfterBlockScalar_IsExemptOnlyForTheFirst`.

**CommentsIndentationRule_Check_SecondCommentAfterBlockScalar_ReportsAtTheNumberSign**: The position of a comment
after a block scalar that follows a comment. This scenario is tested by
`CommentsIndentationRule_Check_SecondCommentAfterBlockScalar_ReportsAtTheNumberSign`.

**CommentsIndentationRule_Check_NumberSignInScalar_IsNotAComment**: A comment inside a block scalar or a quoted scalar
is not a comment. This scenario is tested by `CommentsIndentationRule_Check_NumberSignInScalar_IsNotAComment`.

**CommentsIndentationRule_Check_SeveralDocuments_ComparesWithContentOfEachDocument**: Comments before and after a
document marker are compared with the content of their document. This scenario is tested by
`CommentsIndentationRule_Check_SeveralDocuments_ComparesWithContentOfEachDocument`.

**CommentsIndentationRule_Check_LastCommentWithoutFinalLineBreak_IsComparedWithTheEndOfText**: The comments at the end
of a text without a final line break, which are compared with the column at which the text ends, as in yamllint. This
scenario is tested by `CommentsIndentationRule_Check_LastCommentWithoutFinalLineBreak_IsComparedWithTheEndOfText`.

**CommentsIndentationRule_Check_CrlfAndLf_GiveSameFindings**: Carriage return line feed endings give the same findings
as line feed endings. This scenario is tested by `CommentsIndentationRule_Check_CrlfAndLf_GiveSameFindings`.

**CommentsIndentationRule_Check_AstralCharacters_DoNotShiftTheComparison**: The columns count code points, so that
characters outside the Basic Multilingual Plane before a comment do not shift the indentation that it is compared
with. This scenario is tested by `CommentsIndentationRule_Check_AstralCharacters_DoNotShiftTheComparison`.

**CommentsIndentationRule_Check_TextWithSyntaxError_ChecksCommentsBeforeTheError**: A syntax error does not stop the
rule from checking the comments before the error. This scenario is tested by
`CommentsIndentationRule_Check_TextWithSyntaxError_ChecksCommentsBeforeTheError`.

**CommentsIndentationRule_Check_FailureBeforeContent_ReportsNothing**: A failure before any token was settled leaves
nothing to check and does not throw. This scenario is tested by
`CommentsIndentationRule_Check_FailureBeforeContent_ReportsNothing`.

**CommentsIndentationRule_Create_Options_AcceptsNoneAndRejectsAny**: The rule has its identifier and is created
without options, and any option is reported as unknown together with the others. This scenario is tested by
`CommentsIndentationRule_Create_Options_AcceptsNoneAndRejectsAny`.

**CommentsIndentationRule_Check_NullDocument_ThrowsArgumentNullException**: A null document is rejected when the rule
is called, not when the findings are read. This scenario is tested by
`CommentsIndentationRule_Check_NullDocument_ThrowsArgumentNullException`.

**CommentsIndentationRule_Analyze_MisindentedComment_MovesToTheNearerAcceptedIndentation**: A misindented comment moves
to the nearer accepted indentation, to that of the next content on a tie, or to that of the previous content when it is
nearer, and an accepted comment has no fix. This scenario is tested by
`CommentsIndentationRule_Analyze_MisindentedComment_MovesToTheNearerAcceptedIndentation`,
`CommentsIndentationRule_Analyze_Tie_TakesTheIndentationOfTheNextContent`,
`CommentsIndentationRule_Analyze_NearerPreviousContent_ReplacesTheIndentationByThePreviousOne`,
`CommentsIndentationRule_Analyze_AcceptedComment_ReturnsNoFixes`, and
`CommentsIndentationRule_Fix_Comments_AreReindented`.

**CommentsIndentationRule_Analyze_ConsecutiveComments_FollowTheFirstOne**: Consecutive comments follow the first of
them, and the second comment after a block scalar is checked. This scenario is tested by
`CommentsIndentationRule_Analyze_ConsecutiveComments_FollowTheFirstOne` and
`CommentsIndentationRule_Analyze_SecondCommentAfterBlockScalar_IsChecked`.

**CommentsIndentationRule_Analyze_CommentsThatFollowAMovedComment_MoveWithIt**: The comments after a comment that moves
move with it in its fix and are not reported when they are fine as written, and a reported comment that already stands
where its predecessor goes has a fix that changes nothing, so that a run of any length is fixed in one pass. This
scenario is tested by `CommentsIndentationRule_Analyze_CommentsThatFollowAMovedComment_MoveWithIt`,
`CommentsIndentationRule_Analyze_CommentAlreadyWhereTheFirstGoes_IsReportedAndStays`,
`FixStability_CommentsOfWrongIndentation_AreFixedInOnePass`, and
`FixStability_CommentsBeforeDeeperContent_MoveTogether`.

**CommentsIndentationRule_Analyze_CommentAtEndWithoutFinalLineBreak_AddsTheLineBreak**: The fix of a comment at the end
of a text without a final line break adds the line break and indents the comment as it would be indented with it. This
scenario is tested by `CommentsIndentationRule_Analyze_CommentAtEndWithoutFinalLineBreak_AddsTheLineBreak`.

**CommentsIndentationRule_Analyze_Contract_PhaseRelaxationAndNullArguments**: The fixes are in the layout phase without
a data relaxation, the descriptor states the fixability full, and a null document or context is rejected by the call.
This scenario is tested by `CommentsIndentationRule_Analyze_Contract_PhaseRelaxationAndNullArguments`.
