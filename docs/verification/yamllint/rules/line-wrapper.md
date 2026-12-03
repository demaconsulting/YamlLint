### LineWrapper

#### Verification Approach

The pieces of the wrapping policy are verified at two levels. `GreedyBreaker`, `CommentWrapper`, and
`QuotedScalarWriter` are pure functions, verified with unit tests in `GreedyBreakerTests.cs`, `CommentWrapperTests.cs`,
and `QuotedScalarWriterTests.cs`, and `ScalarTextFixer` is verified with unit tests in `ScalarTextFixerTests.cs` that
build it for a text and apply the edits that it gives, which pass strings or documents and assert on the break points,
the edit, or the written text; the tests of the quoted writer also check that the written scalar loads to the original
value at every width. The planner `LineWrapPlanner` has no tests of its own: it is internal to the `line-length` rule
and is verified through the rule in `LineLengthRuleTests.cs`, with documents built by the `Yaml` helper and the fix
helpers `RuleFixing` and `FixSupport`, which run the real engine and check that the data is unchanged and that a second
run changes nothing. No mocking is used.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- A long comment is re-wrapped with its prefix kept and its paragraph flowing; a URL is a word that is not broken, a
  list item and commented-out YAML get a hanging indent; directives and shebangs are left alone; words longer than the
  limit stay whole and give up the spaces that indent them when the rule then accepts the line.
- A scalar that spans lines keeps the edits of a rule when its value stays the same and is otherwise written as a
  double-quoted scalar, one line of the text on each line, within the limit of the context.
- The breaker fills pieces as full as possible, counts the indent and code points, isolates a single long word, and does
  not break a piece of several words at a distant candidate.
- Folded, plain, and quoted scalars are broken at single spaces with the value kept; a value that does not fit behind
  its key moves to the next line with its tag and anchor; flow collections are broken after commas; an inline comment
  moves above its content when the content fits and a directive does not move.
- The last resort writes a double-quoted scalar of the same value at every width, with escapes, escaped leading spaces,
  no split escapes or pairs, and the trailing blank lines of a block scalar kept; it gives nothing when the width is too
  small.
- A key that is too long becomes an explicit double-quoted key; a list item in a comment that is one long word is split
  into the marker and the word.
- Only lines over the limit change; an alias, an anchor, a tag, and other unbreakable content have no fix.

#### Test Scenarios

**Comment re-wrap**: A long comment breaks at the last space that fits, keeps the indentation and the number signs, and
its overflow flows into the following lines; the paragraph ends at a bare number sign, another prefix, text that is not
prose, and a line that is not a comment; only the lines of the paragraph that change are in the edit. Tested by
`CommentWrapper_Plan_LongComment_BreaksAtTheLastSpaceThatFits`,
`CommentWrapper_Plan_FollowingCommentLines_ReceiveTheOverflow`, `CommentWrapper_Plan_NextLineFits_StopsThere`,
`CommentWrapper_Plan_BareNumberSign_EndsTheParagraph`,
`CommentWrapper_Plan_NextLineWithOtherPrefix_IsNotPartOfTheParagraph`,
`CommentWrapper_Plan_NextLineNotProse_IsNotPartOfTheParagraph`,
`CommentWrapper_Plan_NextLineNotAComment_EndsTheParagraph`,
`CommentWrapper_Plan_SeveralNumberSigns_AreKeptInTheNewLines`,
`CommentWrapper_Plan_IndentedComment_KeepsTheIndentation`, `CommentWrapper_Plan_ParagraphOfManyLines_IsFilledAgain`, and
`CommentWrapper_Plan_CommentBetweenContent_EditCoversOnlyTheCommentLines`.

**Comments left alone**: A comment that fits, a directive, a key without a value, a shebang or a comment without a
space, a prefix without words, and one long word give no edit; a note with a colon and a hyphen in prose are wrapped.
Tested by `CommentWrapper_Plan_CommentThatFits_ReturnsNull`, `CommentWrapper_Plan_Directive_IsLeftAlone`,
`CommentWrapper_Plan_CommentedOutKeyWithoutValue_IsLeftAlone`,
`CommentWrapper_Plan_ShebangOrNoSpaceAfterNumberSign_IsLeftAlone`, `CommentWrapper_Plan_PrefixWithoutWords_IsLeftAlone`,
`CommentWrapper_Plan_OnlyOneLongWord_ReturnsNull`, `CommentWrapper_Plan_NotReallyAListItem_IsWrapped`,
`CommentWrapper_Plan_NoteWithColonAndSeveralWords_IsWrapped`, and
`LineLengthRule_Fix_CommentThatIsNotProse_StaysAndRemainsAsUnfixableProblem`.

**URLs, lists, commented-out YAML, long words, and borders in comments**: A URL is kept whole and the words around it
are wrapped, a list item is wrapped with a hanging indent and takes the overflow in its continuation lines,
commented-out YAML is broken with a hanging indent of two spaces, the spaces that indent a long word are given up when
the rule then accepts the line, a list item that is one long word is split into the marker and the word, and a border of
number signs that is too wide is narrowed. Tested by `CommentWrapper_Plan_UrlInComment_IsAWordThatIsNotBroken`,
`CommentWrapper_Plan_ListItem_IsWrappedWithAHangingIndent`,
`CommentWrapper_Plan_ListItemContinuation_ReceivesTheOverflow`,
`CommentWrapper_Plan_CommentedOutYaml_IsBrokenWithAHangingIndent`,
`CommentWrapper_Plan_LongWordAfterExtraSpaces_GivesUpTheSpacesWhenAccepted`,
`CommentWrapper_Plan_BorderTooWide_GivesUpSpaces`, and `CommentWrapper_Plan_BorderThatCannotFit_IsLeftAlone`.

**Comment words**: A long word stays whole, runs of blanks collapse, code points count once, the line ending of the
document is used, a last line without a terminator is wrapped, and null arguments are rejected. Tested by
`CommentWrapper_Plan_WordLongerThanLimit_IsKeptWhole`, `CommentWrapper_Plan_RunsOfBlanks_CollapseToOneSpace`,
`CommentWrapper_Plan_SurrogatePairs_AreCountedOnce`, `CommentWrapper_Plan_NewLine_IsWrittenBetweenTheNewLines`,
`CommentWrapper_Plan_LastLineWithoutTerminator_IsWrapped`, and
`CommentWrapper_Plan_NullArguments_ThrowArgumentNullException`.

**Own-line comment through the rule**: A long comment of a document is wrapped, and the fix replaces the lines of its
paragraph. Tested by `LineLengthRule_Fix_OwnLineComment_IsWrapped` and
`LineLengthRule_Analyze_OwnLineComment_ReplacesTheLinesOfTheParagraph`.

**Greedy breaking**: Everything fits, one character over, a piece exactly as wide as the limit, many breaks with the
indent counted, the indent not counted for the first piece, a candidate of several characters, no candidates, and a
sentence whose pieces all fit. Tested by `GreedyBreaker_Break_EverythingFits_ReturnsNoBreaks`,
`GreedyBreaker_Break_OneCharacterOver_BreaksAtTheLastCandidateThatFits`,
`GreedyBreaker_Break_PieceExactlyAsWideAsLimit_IsAllowed`,
`GreedyBreaker_Break_ManyBreaks_CountsTheIndentOfTheContinuationLines`,
`GreedyBreaker_Break_Indent_IsNotCountedForTheFirstPiece`,
`GreedyBreaker_Break_CandidateOfSeveralCharacters_NextPieceStartsAtItsEnd`,
`GreedyBreaker_Break_NoCandidates_ReturnsNoBreaks`, `GreedyBreaker_Break_Sentence_AllPiecesFitTheLimit`, and
`GreedyBreaker_Break_NullArguments_ThrowArgumentNullException`.

**Long words and code points**: A single long word is isolated, a long first word is cut off, a first piece of several
words is not broken, leading spaces do not make words, surrogate pairs and lone surrogates count once, ranges that start
inside a pair are counted from the low surrogate, and the index of a code point is a UTF-16 index. Tested by
`GreedyBreaker_Break_SingleLongWord_IsIsolatedOnALine`, `GreedyBreaker_Break_LongFirstWord_IsCutOffFromTheRest`,
`GreedyBreaker_Break_MultiWordFirstPieceWithoutCandidate_IsNotBroken`,
`GreedyBreaker_Break_SingleWordWithLeadingSpaces_IsStillASingleWord`,
`GreedyBreaker_Break_SurrogatePairs_AreCountedOnce`, `GreedyBreaker_CodePoints_Range_CountsCodePoints`,
`GreedyBreaker_CodePoints_LoneSurrogates_CountOneEach`,
`GreedyBreaker_CodePoints_RangeStartsInsideAPair_CountsTheLowSurrogate`,
`GreedyBreaker_IndexOfCodePoint_CodePointCount_ReturnsTheUtf16Index`,
`GreedyBreaker_IndexOfCodePoint_LoneSurrogate_IsOneCodePoint`, and
`BreakPoint_Constructor_Offsets_AreKeptAndCompareByValue`.

**Scalars through the rule**: A folded scalar, a more indented folded line, a plain scalar with the indentation of its
context, a multi-line plain scalar, a scalar that looks like another type, and a quoted scalar are wrapped at spaces
with the value kept, and the break is at the last space that keeps the line within the limit. Tested by
`LineLengthRule_Fix_FoldedScalar_IsWrappedAtSpaces`,
`LineLengthRule_Fix_MoreIndentedFoldedLine_IsFixedWithoutChangingTheValue`,
`LineLengthRule_Fix_PlainScalar_IsBrokenWithTheIndentOfItsContext`,
`LineLengthRule_Fix_MultiLinePlainScalar_KeepsTheIndentOfItsContinuationLines`,
`LineLengthRule_Fix_MultiWordScalarThatLooksLikeAnotherType_IsBrokenAtSpaces`,
`LineLengthRule_Fix_QuotedScalar_IsBrokenAtSingleSpaces`, and
`LineLengthRule_Analyze_PlainScalar_BreaksAtTheSpaceThatKeepsTheLineWithinTheLimit`.

**Value behind its key, flow collections, and inline comments through the rule**: A value moves to the next line with
its tag and anchor, a number is moved and never quoted, also a word that is a number only under YAML 1.2, a flow
collection is broken after commas and a long entry is
quoted, a comment moves above its content only when the content fits, and a directive does not move. Tested by
`LineLengthRule_Fix_ValueThatDoesNotFitBehindItsKey_MovesToTheNextLine`,
`LineLengthRule_Fix_TagAndAnchor_TravelWithTheValue`,
`LineLengthRule_Fix_NumberThatDoesNotFitAndNoWordsAllowed_IsMovedButNeverQuoted`,
`LineLengthRule_Fix_LongWordThatIsANumberUnderYaml12_IsNotQuoted`,
`LineLengthRule_Fix_FlowCollection_IsBrokenAfterCommas`,
`LineLengthRule_Fix_FlowCollectionWithOneLongEntry_QuotesTheEntry`,
`LineLengthRule_Fix_InlineComment_MovesAboveTheContentOnlyWhenTheContentFits`,
`LineLengthRule_Analyze_InlineComment_IsInsertedAboveAndDeletedFromTheLine`, and
`LineLengthRule_Fix_DirectiveCommentBehindContent_IsNotMoved`.

**Last resort through the rule**: A value without a space to break at, a literal scalar (also with trailing blank
lines), and a value that the rule does not accept as a word are rewritten as a double-quoted scalar; the comment in the
header of a block scalar stays behind the quoted scalar, or moves above the entry when it makes the last line too long.
Tested by `LineLengthRule_Fix_HeaderCommentOnLongHeader_MovesAboveTheEntry`,
`LineLengthRule_Fix_CommentBehindMultiLineScalar_MovesAboveTheScalar`,
`FixStability_LongValueWithCommentBehindIt_KeepsTheCommentAndIsStable`,
`LineLengthRule_Fix_NoSingleSpaceToBreakAt_RewritesAsQuotedScalar`,
`LineLengthRule_Fix_LiteralScalar_IsRewrittenAsDoubleQuotedScalar`,
`LineLengthRule_Fix_LiteralScalarWithTrailingBlankLines_KeepsThem`,
`LineLengthRule_Fix_LiteralScalarWithHeaderComment_KeepsTheComment`,
`LineLengthRule_Fix_NonBreakableWordsNotAllowed_RewritesAsQuotedScalar`, and
`LineLengthRule_Analyze_NonBreakableWordsNotAllowed_RewritesTheValueAsQuoted`.

**Quoted writer**: A short value is one line, special and lone surrogate characters are escaped, printable characters
are not, breaks fall after spaces or where the line is full, a space that starts a continuation line is escaped, escapes
and surrogate pairs are not split, trailing spaces are kept, and every width round-trips. Tested by
`QuotedScalarWriter_Write_ShortValue_IsOneQuotedLine`, `QuotedScalarWriter_Write_SpecialCharacter_IsEscaped`,
`QuotedScalarWriter_Write_PrintableCharacter_IsWrittenAsIs`, `QuotedScalarWriter_Write_LoneSurrogate_IsEscaped`,
`QuotedScalarWriter_Write_LongValueWithSpaces_BreaksAfterSpacesWithinTheLimit`,
`QuotedScalarWriter_Write_LongValueWithoutSpaces_CutsWhereTheLineIsFull`,
`QuotedScalarWriter_Write_SpaceAtStartOfContinuationLine_IsEscaped`,
`QuotedScalarWriter_Write_ManyEscapes_AreNotSplitAcrossLines`,
`QuotedScalarWriter_Write_ManySurrogatePairs_AreNotSplitAcrossLines`, `QuotedScalarWriter_Write_TrailingSpaces_AreKept`,
and `QuotedScalarWriter_Write_MixedValue_RoundTripsAtEveryWidth`.

**Quoted writer lines**: A line feed in the value ends a line of the scalar, so that each line of a text is a line of
the scalar, and a line of the text that is longer than the width is still broken. Tested by
`QuotedScalarWriter_Write_LineFeed_EndsTheLineOfTheText` and
`QuotedScalarWriter_Write_LongLineOfAText_IsStillBrokenToTheLimit`.

**Scalars that span lines (ScalarTextFixer)**: The scalar at an offset is found only when it spans lines, the edits of a
rule are kept when the values stay the same and replaced by the rewrite when they change, the text that follows the
rewrite goes with its last edit, the rewrite is planned once for a scalar and keeps the limit of the context, an edit
that breaks the text is never kept, and null arguments are rejected. Tested by
`ScalarTextFixer_ScalarAt_Offset_FindsOnlyScalarsThatSpanLines`,
`ScalarTextFixer_Fix_EditsThatKeepTheValue_AreReturned`,
`ScalarTextFixer_Fix_EditsThatChangeTheValue_AreReplacedByARewrite`,
`ScalarTextFixer_Fix_Appended_FollowsTheRewriteOnly`, `ScalarTextFixer_Fix_SameScalarTwice_GivesTheSameRewrite`,
`ScalarTextFixer_Fix_LineLimitOfTheContext_LimitsTheRewrite`, `ScalarTextFixer_Fix_EditThatBreaksTheText_IsNotKept`, and
`ScalarTextFixer_NullArguments_ThrowArgumentNullException`.

**Quoted writer widths**: The line terminator separates the lines, the first line length and the indent are respected, a
line needs room for a character beside the quote or the backslash, no room gives `null`, a value that exactly fills a
line is one line, and a value one character too wide uses two. Tested by
`QuotedScalarWriter_Write_NewLine_SeparatesTheLines`, `QuotedScalarWriter_Write_FirstLineLengthAndIndent_AreRespected`,
`QuotedScalarWriter_Write_FirstLineRoom_NeedsOneCharacterBesideTheQuoteAndBackslash`,
`QuotedScalarWriter_Write_ContinuationRoom_NeedsTwoCharactersBesideIndentAndBackslash`,
`QuotedScalarWriter_Write_NoRoomForContinuationLines_ReturnsNullEvenForShortValue`,
`QuotedScalarWriter_Write_FirstLineBeyondLimit_ReturnsNull`,
`QuotedScalarWriter_Write_ValueExactlyFillsTheFirstLine_IsOneLine`,
`QuotedScalarWriter_Write_ValueOneCharacterTooWide_UsesTwoLines`, and
`QuotedScalarWriter_Write_NullArguments_ThrowArgumentNullException`.

**Only long lines, and unbreakable lines**: Two long lines have one fix each, a document with nothing to do is
unchanged, a mixed document is clean and stable, astral characters count once, documents are fixed independently, and a
key that is not simple stays a problem, while a long key becomes an explicit key. Tested by
`LineLengthRule_Analyze_TwoLongLines_HaveOneFixEach`, `LineLengthRule_Fix_NothingToDo_LeavesTheTextUnchanged`,
`LineLengthRule_Fix_MixedDocument_IsCleanAndStable`, `LineLengthRule_Fix_AstralCharacters_AreCountedOnce`,
`LineLengthRule_Fix_SeveralDocuments_AreFixedIndependently`,
`LineLengthRule_Fix_UnbreakableItem_StaysAndRemainsAsUnfixableProblem`,
`LineLengthRule_Fix_LongKeyThatIsNotSimple_StaysAndRemainsAsUnfixableProblem`,
`LineLengthRule_Fix_LongKey_BecomesExplicitQuotedKey`,
`CommentWrapper_Plan_ListItemOfOneLongWord_PutsTheWordOnItsOwnLine`, and
`LineLengthRule_Fix_CommentListItemThatIsOneLongWord_PutsTheWordOnItsOwnLine`.

**Block scalar header and closing bracket**: The header of a block scalar that does not fit behind its key moves to the
line below the key, with LF and CRLF endings, and a scalar in a flow collection that ends within the limit is broken
when the closing bracket is beyond it. Tested by
`LineLengthRule_Fix_BlockScalarHeaderBehindLongKey_MovesToItsOwnLine` and
`LineLengthRule_Fix_ScalarBeforeTheClosingBracketBeyondTheLimit_IsWrapped`.

**One-line writers**: A value is written on one line as a double-quoted scalar with the characters that cannot stand for
themselves escaped, or as a single-quoted scalar with the quotes doubled, and the parser reads the value back; a value
that a single-quoted scalar cannot hold gives none, and a null value is rejected. Tested by
`QuotedScalarWriter_WriteDouble_Value_IsEscapedAndRoundTrips`,
`QuotedScalarWriter_WriteSingle_Value_IsQuotedAndRoundTrips`,
`QuotedScalarWriter_WriteSingle_UnrepresentableValue_ReturnsNull`, and
`QuotedScalarWriter_WriteOneLine_NullValue_ThrowsArgumentNullException`.
