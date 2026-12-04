### LineWrapper

#### Verification Approach

The pieces of the wrapping policy are verified at two levels. `GreedyBreaker`, `CommentWrapper`, `FoldedScalarWriter`,
and `QuotedScalarWriter` are pure functions, verified with unit tests in `GreedyBreakerTests.cs`,
`CommentWrapperTests.cs`, `FoldedScalarWriterTests.cs`, and `QuotedScalarWriterTests.cs`, and `ScalarTextFixer` is
verified with unit tests in `ScalarTextFixerTests.cs` that build it for a text and apply the edits that it gives, which
pass strings or documents and assert on the break points, the edit, or the written text; the tests of the quoted writer
also check that the written scalar loads to the original value at every width, and the tests of the folded writer read
the folded block back with YamlDotNet. The planner `LineWrapPlanner` has no tests of its own: it is internal to the
`line-length` rule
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
- Plain and quoted scalars are broken at single spaces in their style with the value kept, only when every line fits; a
  value that does not fit behind its key moves to the next line with its tag and anchor; flow collections are broken
  after commas only when every line fits; the paragraph of a folded scalar that holds a long line is re-flowed, and its
  more-indented lines, blank lines, header, and chomping stay.
- A literal block scalar, a key, a word that does not fit, a flow collection that cannot be wrapped exactly, a
  more-indented folded line, and a line with a comment behind its content are left as they are with their reasons; a
  comment behind content is never moved, also when it is a `# yamllint` directive, and an explicit key (`? key`, also a
  block scalar) is a key.
- With the unsafe fixes, a quoted value with line feeds becomes a folded block of the same value, with its anchor, tag,
  and indentation indicator; it is not folded when it is in a flow collection, has a character that a folded block
  cannot hold, a line that ends in white space, too many blank lines, a comment behind its last line, or blank or
  comment lines below it that the block would take in, or would end the file with a blank line. Without them, the
  in-place wrap is the safe fix and a fold that is the only way is an unsafe fix. With them, the fold carries the
  in-place wrap as its fallback, so that a run with unsafe fixes never fixes fewer lines than a run without them.
- The quoted writer writes a double-quoted scalar of the same value at every width, with escapes, escaped leading
  spaces, no split escapes or pairs; it gives nothing when the width is too small.
- A list item in a comment that is one long word is split into the marker and the word.
- Only lines over the limit, and the paragraph of a folded scalar that holds one, change; an alias, an anchor, a tag,
  and other unbreakable content have no fix.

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

**Scalars through the rule**: A plain scalar with the indentation of its context, a sequence entry and a mapping entry
in a sequence that continue two spaces deeper, a multi-line plain scalar, a scalar that looks like another type, a
quoted scalar, a double-quoted value with escaped line feeds (wrapped in place by default), and values with runs of
spaces and a tab are wrapped at single spaces with the value and the style kept, and the break is at the last space
that keeps the line within the limit. Tested by `LineLengthRule_Fix_PlainScalar_IsBrokenWithTheIndentOfItsContext`,
`LineLengthRule_Fix_SequenceAndNestedEntries_ContinueTwoSpacesDeeper`,
`LineLengthRule_Fix_MultiLinePlainScalar_KeepsTheIndentOfItsContinuationLines`,
`LineLengthRule_Fix_MultiWordScalarThatLooksLikeAnotherType_IsBrokenAtSpaces`,
`LineLengthRule_Fix_QuotedScalar_IsBrokenAtSingleSpaces`,
`LineLengthRule_Fix_DoubleQuotedWithEscapedLineFeeds_IsWrappedInPlaceByDefault`,
`LineLengthRule_Fix_RunsOfSpacesAndTab_AreNeverBreakPoints`, and
`LineLengthRule_Analyze_PlainScalar_BreaksAtTheSpaceThatKeepsTheLineWithinTheLimit`.

**Folded paragraphs through the rule**: A long line of a folded scalar re-flows its paragraph: the experiment value at
120, a paragraph next to a more-indented line, a tab-led line, a run of spaces, keep chomping with its blank lines, two
long lines in one paragraph, and a sequence entry; a more-indented or tab-led long line is left with its reason, and a
paragraph with white space at a line end or under an indentation indicator is left with its reason. Tested by
`LineLengthRule_Fix_FoldedScalar_IsWrappedAtSpaces`, `LineLengthRule_Fix_FoldedScalar_ReflowsTheRunOfTheLongLine`,
`LineLengthRule_Fix_FoldedRun_IsReflowedAndTheRestStays`,
`LineLengthRule_Fix_MoreIndentedFoldedLine_IsReportedWithTheMoreIndentedReason`, and
`LineLengthRule_Fix_FoldedParagraphThatIsNotExact_IsReported`.

**Value behind its key and flow collections through the rule**: A value moves to the next line with its tag and anchor,
also a word that is a number only under YAML 1.2, which is never quoted; a flow collection is broken after commas; a
flow collection with one long entry is left with the flow reason. Tested by
`LineLengthRule_Fix_ValueThatDoesNotFitBehindItsKey_MovesToTheNextLine`,
`LineLengthRule_Fix_TagAndAnchor_TravelWithTheValue`, `LineLengthRule_Fix_LongWordThatIsANumberUnderYaml12_IsNotQuoted`,
`LineLengthRule_Fix_FlowCollection_IsBrokenAfterCommas`, and
`LineLengthRule_Fix_FlowCollectionWithOneLongEntry_IsReportedWithTheFlowReason`.

**Comments behind content through the rule**: A comment behind a plain value, behind a value in an indented mapping,
with carriage return line feeds, behind a long prose value, behind a flow collection, behind the header of a block
scalar, and behind the last line of a scalar that spans lines is never moved and the line is never broken; the reason
says whether the comment alone makes the line too long. The SHA-pinned action of issue 22 keeps its version comment,
with the default limit and with 120. A directive comment behind content is not moved and the line is left with the
reason of a comment, for a `disable-line` and a range directive of another rule and behind the header of a block scalar;
a `line-length` directive leaves no problem and no note. Tested by
`LineLengthRule_Fix_InlineComment_IsNeverMovedOffItsLine`, `LineLengthRule_Analyze_InlineComment_HasNoEditsAndAReason`,
`LineLengthRule_Fix_ShaPinnedUses_KeepsTheCommentAndIsReported`,
`LineLengthRule_Fix_ProseValueWithComment_IsLeftAndReported`, `LineLengthRule_Fix_HeaderComment_StaysAndIsReported`,
`LineLengthRule_Fix_CommentBehindMultiLineScalar_StaysAndIsReported`,
`FixStability_LongValueWithCommentBehindIt_KeepsTheCommentAndIsStable`,
`LineLengthRule_Fix_DirectiveCommentBehindContent_IsNotMoved`, and
`LineLengthRule_Fix_DirectiveForAnotherRuleBehindContent_IsLeftWithTheCommentReason`.

**Literal blocks, keys, and words through the rule**: The literal block of issue 21 is left with the literal reason at
4:121; literal blocks with chomping, an indentation indicator, in a sequence, in a nested mapping, with carriage return
line feeds, with several long lines, with trailing blank lines, and with a header comment are left; a script is left
with each long line reported; a key in a block mapping, before a block scalar, behind a sequence entry, in a flow
mapping, and as an explicit key (plain, with an anchor and a tag, in a sequence entry, in a flow mapping before its
closing brace, and as a folded or literal block scalar) is left with the key reason; doubled and escaped spaces, a
tagged or anchored word, forty words joined by two
spaces, a word when long words are not allowed, and a number are left with the break reason. Tested by
`LineLengthRule_Fix_LiteralScalar_IsReportedWithTheLiteralReason`,
`LineLengthRule_Fix_LiteralScalarForms_AreLeftUnchanged`, `LineLengthRule_Fix_LiteralScript_IsReportedAndUnchanged`,
`LineLengthRule_Analyze_LiteralScalarLine_HasNoEditsAndAReason`,
`LineLengthRule_Fix_LongKey_IsReportedWithTheKeyReason`,
`LineLengthRule_Fix_NoSingleSpaceToBreakAt_IsReportedWithTheBreakReason`,
`LineLengthRule_Fix_OnlyDoubleSpaces_IsReportedWithTheBreakReason`,
`LineLengthRule_Fix_NonBreakableWordsNotAllowed_IsReportedWithTheBreakReason`,
`LineLengthRule_Analyze_NonBreakableWordsNotAllowed_IsReportedWithTheBreakReason`, and
`LineLengthRule_Fix_NumberThatDoesNotFitAndNoWordsAllowed_IsLeftUnchanged`.

**Unsafe fold through the rule**: With the unsafe fixes, the message of the experiment becomes a folded block, and the
safe run keeps it double-quoted; a fold keeps the anchor and the tag, works in a sequence entry, and adds the
indentation indicator; a value in a flow collection, with a carriage return, a line separator, or a bell, with a line
that ends in a space, with more blank lines than empty-lines allows, with a comment behind its last line, with a keep
fold followed by a blank line or at the end of the file, or with a deeper comment line below it is wrapped in place
instead; the in-place wrap is the safe fix and the fold the unsafe one; a value that only the fold can shorten
is fixable with the unsafe fixes; and a value that neither can shorten is reported with the reason of the fold. Tested
by `LineLengthRule_Fix_UnsafeQuotedValueWithLineFeeds_BecomesFoldedBlock`,
`LineLengthRule_Fix_UnsafeFold_KeepsAnchorTagAndIndentation`, `LineLengthRule_Fix_UnsafeFoldRefusals_AreWrappedInPlace`,
`LineLengthRule_Analyze_QuotedWithLineFeeds_PrefersInPlaceWrapUnlessUnsafe`,
`LineLengthRule_Fix_OnlyTheFoldFits_IsUnsafeFixable`, and `LineLengthRule_Fix_UnsafeFoldNotPossible_ReportsWhy`.

**Unsafe fold fallback**: With the unsafe fixes, the fold carries the in-place wrap as its fallback, and the safe fix
has none; for a keep fold before a blank line or at the end of the file, a fold with a deeper comment line below it, a
fold that succeeds, a value without a line feed, and the message of the `quoted` help example, a run with the unsafe
fixes leaves no more long lines than a run without them, keeps the data, and has no refusal for a changed value.
Tested by `LineLengthRule_Analyze_UnsafeFold_HasTheInPlaceWrapAsFallback` and
`LineLengthRule_Fix_UnsafeFixes_FixEveryLineThatTheDefaultRunFixes`.

**Folded writer**: Paragraphs get one blank line per line feed, more-indented lines one fewer, a first line that starts
with a space or a tab gets the indentation indicator, the trailing line feeds choose the chomping, leading line feeds
are blank lines, and every kind of value reads back the same with YamlDotNet; a character that is not printable, an
unpaired surrogate, a byte order mark, a carriage return, a next line, and the line and paragraph separators, a line
that ends in white space, a value of line feeds only, too many blank lines, a word longer than the limit that the rule
does not accept, and an indicator above 9 are refused, and null arguments are rejected. Tested by
`FoldedScalarWriter_Write_Paragraphs_WriteOneBlankLinePerLineFeed`,
`FoldedScalarWriter_Write_MoreIndentedLines_UseOneBlankLineFewer`,
`FoldedScalarWriter_Write_FirstLineStartsWithWhiteSpace_AddsIndentationIndicator`,
`FoldedScalarWriter_Write_TrailingLineFeeds_ChooseChomping`, `FoldedScalarWriter_Write_LeadingLineFeeds_AreBlankLines`,
`FoldedScalarWriter_Write_Values_RoundTripThroughYamlDotNet`,
`FoldedScalarWriter_Write_CharacterThatAFoldedBlockCannotHold_ReturnsReason`,
`FoldedScalarWriter_Write_LineEndingInWhiteSpace_ReturnsReason`, `FoldedScalarWriter_Write_OnlyLineFeeds_ReturnsReason`,
`FoldedScalarWriter_Write_TooManyBlankLines_ReturnsReason`,
`FoldedScalarWriter_Write_WordLongerThanLimit_ReturnsReasonUnlessAccepted`, and
`FoldedScalarWriter_Write_IndicatorOutOfRangeAndNullArguments_AreRefused`.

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
unchanged, a mixed document is stable and leaves only its literal line, astral characters count once, documents are
fixed independently, and an alias and a tag stay a problem without a reason. Tested by
`LineLengthRule_Analyze_TwoLongLines_HaveOneFixEach`, `LineLengthRule_Fix_NothingToDo_LeavesTheTextUnchanged`,
`LineLengthRule_Fix_MixedDocument_IsStableAndLeavesOnlyTheLiteralLine`,
`LineLengthRule_Fix_AstralCharacters_AreCountedOnce`, `LineLengthRule_Fix_SeveralDocuments_AreFixedIndependently`,
`LineLengthRule_Fix_UnbreakableItem_StaysAndRemainsAsUnfixableProblem`,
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
