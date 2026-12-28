### TokenStream

#### Verification Approach

`TokenStream` is verified with unit tests in `TokenStreamTests.cs`, which also cover `SourceToken`, `SourceComment`, and
`TokenFailure`. The unit reads text with the real SharpYaml scanner and uses the real `SourceDocument` for positions, so
no mocking is used. The tests build documents with the `Yaml` helper, which makes line endings and a missing final line
feed explicit, read the token view, and assert on the kinds, extents, comments, and failures. The facts about the
scanner that the unit relies on (offsets in UTF-16 units, the extents of the tokens, the position of the end of the
stream, comments between tokens and in block scalar headers, and the strictness that `LenientYaml` reports) are pinned
separately by the OTS tests of SharpYaml. One test reads every YAML file of the repository and asserts that the start
offsets never decrease, which is the property that the placement of comments relies on.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- The tokens of a document that uses every kind of token are listed in stream order, and the empty text has only the
  stream start and end.
- Scalars have their style, and a token without text has an empty extent.
- Scalars carry their decoded value, anchors and aliases their names, tags their handle and suffix, and every other
  token an empty value.
- A bracket or brace is one character, a document end marker three, and a directive covers its text without a trailing
  comment; the question mark of an explicit key is one character and a simple key is empty.
- Offsets count UTF-16 units, columns count code points, and carriage return and line feed text gives the same lines
  and columns as line feed text.
- The end of the stream is on the line after the last line only when the text ends with a line break.
- Comments are listed in text order with their text (trailing spaces kept, terminator left out), position, inline
  flag, neighbors, previous comment of the same gap, and block scalar flag; a number sign in a scalar and a comment
  in a block scalar header are not comments.
- A failure keeps the earlier tokens, is reported with a position and a reason without throwing, limits the checked
  tokens and the comments to those followed by two more tokens, and ends at the first failure of the scanner; text
  without a failure is checked completely.
- A layout that PyYAML accepts and SharpYaml rejects (a flow collection at the indentation of its block, a
  single-quoted continuation that is not indented, a comment glued to `}` or a single-quoted scalar, an alias key
  directly followed by its colon) is read, with every mark at its place in the given text; a layout that PyYAML rejects
  too, an error that no space cures, a global tag that is not a URI, and a document nested deeper than 1,000 levels stay
  errors.
- A tab between tokens, which the scanner reads but the scanner of PyYAML does not, is a failure at the tab: the
  tokens that start at or after it are left out and the limits of a failure apply; a tab inside a quoted scalar, a block
  scalar, or a comment is no failure.
- The lists are read-only, the stream is the same when read from many threads, and invalid arguments are rejected.

#### Test Scenarios

**TokenStream_Read_NullDocument_ThrowsArgumentNullException**: A `null` document is rejected, naming the argument.
This scenario is tested by `TokenStream_Read_NullDocument_ThrowsArgumentNullException`.

**TokenStream_Read_EmptyText_HasOnlyStreamStartAndEnd**: The empty text has two tokens at line 1, column 1, no
comment, no failure, and both tokens may be checked. This scenario is tested by
`TokenStream_Read_EmptyText_HasOnlyStreamStartAndEnd`.

**TokenStream_Read_CommentOnlyText_HasCommentsBetweenStreamStartAndEnd**: A text of two comment lines has only the
stream tokens and both comments between them. This scenario is tested by
`TokenStream_Read_CommentOnlyText_HasCommentsBetweenStreamStartAndEnd`.

**TokenStream_Read_MixedDocument_ReportsKindsInStreamOrder**: A document with a directive, flow and block
collections, an explicit key, an alias, a tag, an anchor, and a document end gives the kinds in stream order. This
scenario is tested by `TokenStream_Read_MixedDocument_ReportsKindsInStreamOrder`.

**TokenStream_Read_Scalars_ReportTheirStyle**: Plain, single-quoted, double-quoted, literal, and folded scalars have
their style, and other tokens have none. This scenario is tested by `TokenStream_Read_Scalars_ReportTheirStyle`.

**TokenStream_Read_FlowBracketsAndBraces_AreOneCharacterWide**: The brackets and braces of a flow collection are one
character wide. This scenario is tested by `TokenStream_Read_FlowBracketsAndBraces_AreOneCharacterWide`.

**TokenStream_Read_DocumentEnd_IsThreeCharactersWide**: A document end marker is three characters wide, with and
without a final line feed. This scenario is tested by `TokenStream_Read_DocumentEnd_IsThreeCharactersWide`.

**TokenStream_Read_Directives_CoverTheirTextWithoutTrailingComment**: Directives end before the spaces and the
comment that follow them, and the comments are listed as inline comments. This scenario is tested by
`TokenStream_Read_Directives_CoverTheirTextWithoutTrailingComment`.

**TokenStream_Read_Indicators_HaveTheirWidth**: A simple key is empty, the question mark of an explicit key is one
character, and the value, block entry, and flow entry are one character. This scenario is tested by
`TokenStream_Read_Indicators_HaveTheirWidth`.

**TokenStream_Read_AnchorAliasAndTag_CoverTheirText**: Anchors, aliases, and tags cover the written text. This
scenario is tested by `TokenStream_Read_AnchorAliasAndTag_CoverTheirText`.

**TokenStream_Read_AstralCharacter_OffsetsCountUnitsAndColumnsCountCodePoints**: A character outside the Basic
Multilingual Plane counts twice in the offset and once in the column. This scenario is tested by
`TokenStream_Read_AstralCharacter_OffsetsCountUnitsAndColumnsCountCodePoints`.

**TokenStream_Read_Crlf_GivesSameLinesAndColumnsAsLf**: The same document with both line endings gives the same
extents and comments, and the offsets shift by one per line. This scenario is tested by
`TokenStream_Read_Crlf_GivesSameLinesAndColumnsAsLf`.

**TokenStream_Read_StreamEnd_FollowsTheFinalLineBreak**: The stream end is on line 2, column 1 after a final line
feed and on line 1 just after the text otherwise. This scenario is tested by
`TokenStream_Read_StreamEnd_FollowsTheFinalLineBreak`.

**TokenStream_Read_Comments_ReportTextPositionAndNeighbors**: A leading, a trailing, and two own-line comments have
their text, positions, inline flags, neighbors, and previous comments of the same gap. This scenario is tested by
`TokenStream_Read_Comments_ReportTextPositionAndNeighbors`.

**TokenStream_Read_CommentText_KeepsTrailingSpacesWithoutTerminator**: For both line endings the text of a comment
keeps its trailing spaces and leaves out the terminator. This scenario is tested by
`TokenStream_Read_CommentText_KeepsTrailingSpacesWithoutTerminator`.

**TokenStream_Read_HashInsideScalars_IsNotAComment**: A number sign in quoted, plain, and block scalars is not a
comment. This scenario is tested by `TokenStream_Read_HashInsideScalars_IsNotAComment`.

**TokenStream_Read_BlockScalarHeaderComment_IsDroppedAndFollowingCommentIsMarked**: For four block scalar headers,
the comment in the header is dropped, and the comment after the scalar is listed and marked as following a block
scalar. This scenario is tested by `TokenStream_Read_BlockScalarHeaderComment_IsDroppedAndFollowingCommentIsMarked`.

**TokenStream_Read_CommentAfterPlainScalar_DoesNotFollowBlockScalar**: A comment after a plain scalar is not marked.
This scenario is tested by `TokenStream_Read_CommentAfterPlainScalar_DoesNotFollowBlockScalar`.

**TokenStream_Read_CommentsAfterMarkers_AreInline**: Comments after a document start and a hyphen are inline, and an
indented comment on its own line is not. This scenario is tested by `TokenStream_Read_CommentsAfterMarkers_AreInline`.

**TokenStream_Read_CommentAfterAstralCharacter_ColumnCountsCodePoints**: The column of a comment counts code points
and its offset counts UTF-16 units. This scenario is tested by
`TokenStream_Read_CommentAfterAstralCharacter_ColumnCountsCodePoints`.

**TokenStream_Read_UnterminatedQuote_ReportsFailureAndKeepsEarlierTokens**: An unclosed quote gives a failure at the
quote, keeps the earlier tokens, and limits the checked tokens to all but the last two. This scenario is tested by
`TokenStream_Read_UnterminatedQuote_ReportsFailureAndKeepsEarlierTokens`.

**TokenStream_Read_FailureWithoutPosition_ReportsFailureAtEndOfLastToken**: A failure without a position (a verbatim tag
that is not a URI) is reported at
the end of the last token that was read. This scenario is tested by
`TokenStream_Read_FailureWithoutPosition_ReportsFailureAtEndOfLastToken`.

**TokenFailure_IsParserFailure_ExceptionType_DecidesWhetherItIsATextFailure**: Every exception type counts as a failure
of the text except out of memory, an access violation, and a cancellation, and a missing exception is rejected. This
scenario is tested by `TokenFailure_IsParserFailure_ExceptionType_DecidesWhetherItIsATextFailure` and
`TokenFailure_IsParserFailure_NullException_ThrowsArgumentNullException`.

**TokenStream_Read_RepeatedErrorToken_StopsAtTheFirst**: A text for which the scanner reports error tokens forever is
read to its first error token. This scenario is tested by `TokenStream_Read_RepeatedErrorToken_StopsAtTheFirst`.

**TokenStream_Read_TabBetweenTokens_StopsLikeAScannerFailureOfPyYaml**: A mapping with comments, and a tab after the
colon of its second entry, has the failure at the tab, tokens that all start before it, a checked count that leaves out
the last two tokens, and only the comment before the tab. This scenario is tested by
`TokenStream_Read_TabBetweenTokens_StopsLikeAScannerFailureOfPyYaml`.

**TokenStream_Read_TabInsideTokens_HasNoFailure**: A tab inside a quoted scalar, a block scalar, and a comment gives no
failure and every token is checked. This scenario is tested by `TokenStream_Read_TabInsideTokens_HasNoFailure`.

**TokenStream_Read_TabIndentation_ReportsFailure**: Tab indentation gives a failure and not an exception. This
scenario is tested by `TokenStream_Read_TabIndentation_ReportsFailure`.

**TokenStream_Read_Failure_LimitsCheckedTokensAndComments**: After a failure the comment before the held-back tokens
is kept and the comment after them is not. This scenario is tested by
`TokenStream_Read_Failure_LimitsCheckedTokensAndComments`.

**TokenStream_Read_WellFormedText_HasNoFailureAndChecksEveryToken**: Well-formed text has no failure and every token
may be checked. This scenario is tested by `TokenStream_Read_WellFormedText_HasNoFailureAndChecksEveryToken`.

**TokenStream_Read_RepositoryYamlFiles_StartOffsetsNeverDecrease**: Every YAML file of the repository is read; the
start offsets never decrease, every extent is ordered, and every start equals the position that the document gives for
its offset. This scenario is tested by `TokenStream_Read_RepositoryYamlFiles_StartOffsetsNeverDecrease`.

**TokenStream_Read_EntriesWithoutKey_KeepStartOffsetsOrdered**: A mapping entry without a key, which the scanner gives
an empty key at an earlier position, keeps the start offsets in order, with the empty key at its value indicator. This
scenario is tested by `TokenStream_Read_EntriesWithoutKey_KeepStartOffsetsOrdered`.

**TokenStream_Lists_CastToMutableCollection_CannotChangeStream**: The lists are read-only when cast to a mutable
interface. This scenario is tested by `TokenStream_Lists_CastToMutableCollection_CannotChangeStream`.

**TokenStream_Read_ManyThreads_GiveEqualStreams**: Sixteen parallel reads of one document give equal tokens. This
scenario is tested by `TokenStream_Read_ManyThreads_GiveEqualStreams`.

**SourceToken_Constructor_EndBeforeStart_ThrowsArgumentException**: A token whose end is before its start is rejected,
naming the end. This scenario is tested by `SourceToken_Constructor_EndBeforeStart_ThrowsArgumentException`.

**TokenStream_Read_ScalarAnchorAliasAndTag_CarryTheirValue**: A document with an anchored scalar, an alias, a tagged
scalar, a double-quoted scalar with an escape, a single-quoted scalar with a doubled quote, and a plain scalar of two
lines gives the decoded value of each scalar, the names of the anchor and the alias, the handle and suffix of the
tag, and an empty value for every other token. This scenario is tested by
`TokenStream_Read_ScalarAnchorAliasAndTag_CarryTheirValue`.

**SourceToken_Constructor_NullValue_ThrowsArgumentNullException**: A token without value is rejected, naming the
value. This scenario is tested by `SourceToken_Constructor_NullValue_ThrowsArgumentNullException`.

**SourceComment_Constructor_NullText_ThrowsArgumentNullException**: A comment without text is rejected, naming the
text. This scenario is tested by `SourceComment_Constructor_NullText_ThrowsArgumentNullException`.

**TokenFailure_Constructor_NullMessage_ThrowsArgumentNullException**: A failure without a message is rejected, naming
the message. This scenario is tested by `TokenFailure_Constructor_NullMessage_ThrowsArgumentNullException`.

`LenientYamlTests.cs` verifies `LenientYaml` (`ParsedEvents`), which is part of this unit. It reads the text with the
real SharpYaml parser, once, and asserts on the failure and on the marks of the text.

**ParsedEvents_Read_WellFormedText_IsReadWithMarksOfTheText**: A flow sequence whose lines are indented more than their
block is read, every scalar is at its place in the text, and a `null` text is rejected. This scenario is tested by
`ParsedEvents_Read_WellFormedText_IsReadWithMarksOfTheText`.

**ParsedEvents_Read_FlowContentAtBlockIndent_IsAFailure**: The content or the closing indicator of a flow collection at
or left of the indentation of its block (a closing bracket or brace, a quoted scalar, a tag, and a plain scalar that
starts or continues a line) is a failure with the reason of the reader. This scenario is tested by
`ParsedEvents_Read_FlowContentAtBlockIndent_IsAFailure`.

**ParsedEvents_Read_QuotedContinuationNotIndented_IsAFailure**: A single-quoted and a double-quoted scalar with an
unindented continuation line are failures with the reason of the reader. This scenario is tested by
`ParsedEvents_Read_QuotedContinuationNotIndented_IsAFailure`.

**ParsedEvents_Read_CommentGluedToToken_IsAFailure**: A comment glued to `}`, `'`, `]`, or `"` is a failure. This
scenario is tested by `ParsedEvents_Read_CommentGluedToToken_IsAFailure`.

**ParsedEvents_Read_TagCharactersOfYaml11_AreFailures**: A tag with `!`, `,`, or `[` in it, and the tag `!!`, are
failures, and `!!map` and `!local` are not. This scenario is tested by
`ParsedEvents_Read_TagCharactersOfYaml11_AreFailures`.

**ParsedEvents_Read_ErrorInTheText_KeepsTheFailureAndTheEventsBefore**: An error in the text keeps the failure and the
events before it. This scenario is tested by `ParsedEvents_Read_ErrorInTheText_KeepsTheFailureAndTheEventsBefore`.

**ParsedEvents_Read_Tags_RejectGlobalTagsThatAreNotUris**: A global tag that is not a URI is a failure without a
position, and a local tag is read. This scenario is tested by `ParsedEvents_Read_Tags_RejectGlobalTagsThatAreNotUris`.

**ParsedEvents_Read_NestingBeyondTheLimit_FailsWithAYamlException**: A document nested 1,000 levels is read, and one
nested 1,001 levels fails. This scenario is tested by `ParsedEvents_Read_NestingBeyondTheLimit_FailsWithAYamlException`.

`OldReaderCompatibilityTests.cs` verifies the behaviors that the unit keeps from the reader before SharpYaml and the
layouts of YAML 1.1 that are syntax problems, through the linter, the fixer, and the settings loader.

**YamlLinter_LintText_LineSeparatorCharacterInsideAScalar_IsASyntaxProblem** and
**YamlLinter_LintText_LineSeparatorCharacterAsLineBreak_IsAccepted**: The next line, line separator, and paragraph
separator characters are line breaks as before. These scenarios are tested by the tests of the same names, and
`SettingsLoader_Parse_LineSeparatorCharacter_CountsAsALine` counts them as lines of a configuration.

**YamlLinter_LintText_BlockScalarEndingInWhiteSpace_EndOfFileFixIsNotOffered**,
**YamlLinter_LintText_BlockScalarWithoutDeepSpacesAtTheEnd_EndOfFileFixIsOffered**, and
**YamlLinter_LintText_PlainValueWithoutLineBreakAtTheEnd_EndOfFileFixIsOffered**: The end-of-file fix is refused where
a block scalar ends the text in spaces that go beyond its indentation, and offered where they do not, where the scalar
has no line with text, and for other scalars, as before. These scenarios are tested by the tests of the same names.

**YamlLinter_LintText_LayoutsThatWereSyntaxProblems_StayThat**,
**YamlLinter_LintText_TagFollowedByPunctuationInFlow_IsASyntaxProblemAsBefore**,
**YamlFixer_FixText_FixThatMakesATagTouchPunctuation_IsRefused**, and
**YamlLinter_LintText_PlainContinuationInFlowNotIndented_IsASyntaxProblem**: The layouts that were syntax problems stay
syntax problems, and a fix that would make a tag touch punctuation is refused. These scenarios are tested by the tests
of the same names.

**YamlLinter_LintText_TagCharactersOfYaml11_AreSyntaxProblems** and
**YamlLinter_LintText_LayoutsOfYaml11_AreSyntaxProblems**: The layouts of YAML 1.1 that YAML 1.2 does not allow (tag
characters, flow content and closers at the block indentation, unindented quoted continuations, glued comments, an alias
key written `*a:`, and control characters) are syntax problems. These scenarios are tested by the tests of the same
names.

**YamlLinter_LintText_LayoutsOfRealFiles_AreAccepted**: Layouts found in real files that YAML 1.2 allows are accepted.
This scenario is tested by `YamlLinter_LintText_LayoutsOfRealFiles_AreAccepted`.

**SettingsLoader_Parse_SecondDocument_IsReportedWhereTheReaderBeforePutIt**,
**SettingsLoader_Parse_AliasErrors_AreReportedAtTheStartOfTheText**, and
**SettingsLoader_Parse_DoubleQuotedContinuationNotIndented_UsesTheOldWords**: The positions and the words of the
diagnostics of a configuration are those of the reader before SharpYaml. These scenarios are tested by the tests of the
same names.
