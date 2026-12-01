### FixEdits

#### Verification Approach

`FixEdits` and `BlockScalarContent` are verified with unit tests in `FixEditsTests.cs` and `BlockScalarContentTests.cs`.
The units are pure functions of a `SourceDocument`, which the tests create from texts that the `Yaml` helper builds, so
nothing is mocked. The tests assert on the exact edits (offsets and replacements) or, for the block scalar content, on
the set of line numbers.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- A marker alone on its line is removed with its line; a marker with content is removed with the blanks after it.
- The reindent edits cover exactly the deeper lines of the block, stop at shallower content, are not ended by blank
  lines, and never remove more spaces than a line has; an amount that is not positive gives none.
- Edits are added to a fix only when the gap shrinks in front of a block collection.
- The lines of the content of literal and folded scalars are found, keep-chomped blank lines included, and the header is
  not content; a text without a block scalar gives none.
- Null arguments are rejected.

#### Test Scenarios

**Marker removal**: A marker alone on its line deletes the line, also for a document end marker; a marker with content
deletes the marker and the blanks. Tested by `FixEdits_RemoveMarker_MarkerAloneOnLine_DeletesTheWholeLine`,
`FixEdits_RemoveMarker_DocumentEndMarker_DeletesTheWholeLine`, and
`FixEdits_RemoveMarker_MarkerWithContentOnLine_DeletesMarkerAndBlanks`.

**Reindent**: Deeper lines lose the amount and the block ends at shallower content, a non-positive amount gives no
edits, an amount larger than the indentation removes only what is there, blank lines inside do not end the block, a
nested indicator stops at a line as shallow as itself, and a block to the end of the document covers the last line.
Tested by `FixEdits_Reindent_DeeperLines_LoseTheAmountAndTheBlockEndsAtShallowerContent`,
`FixEdits_Reindent_AmountNotPositive_ProducesNoEdits`,
`FixEdits_Reindent_AmountLargerThanIndentation_RemovesOnlyWhatIsThere`,
`FixEdits_Reindent_BlankLinesInside_DoNotEndTheBlock`,
`FixEdits_Reindent_NestedIndicator_StopsAtLineAsShallowAsTheIndicator`, and
`FixEdits_Reindent_BlockToEndOfDocument_CoversTheLastLine`.

**Reindent added to a fix**: A shrinking gap in front of a block collection gets the edits; a growing or equal gap, a
fix without edits, and a token that does not start a block collection leave the fix unchanged. Tested by
`FixEdits_WithReindent_ShrinkingGapBeforeBlock_AddsTheReindentEdits`,
`FixEdits_WithReindent_GrowingGap_ReturnsTheFixUnchanged`, `FixEdits_WithReindent_SameSizeGap_ReturnsTheFixUnchanged`,
`FixEdits_WithReindent_UnfixableFix_ReturnsTheFixUnchanged`, and
`FixEdits_WithReindent_NextIsNotBlockCollection_ReturnsTheFixUnchanged`.

**Block scalar lines**: The lines after the header of a literal and of a folded scalar, none without a scalar, the last
line of a scalar at the end of the text without a line feed, the blank lines of a keep-chomped scalar, blank lines
inside, nested and several scalars, and a header with an indicator and a comment. Tested by
`BlockScalarContent_Lines_LiteralScalar_ReturnsTheLinesAfterTheHeader`,
`BlockScalarContent_Lines_FoldedScalar_ReturnsTheLinesAfterTheHeader`,
`BlockScalarContent_Lines_NoBlockScalar_ReturnsNothing`,
`BlockScalarContent_Lines_ScalarAtEndOfTextWithoutLineFeed_ReturnsTheLastLine`,
`BlockScalarContent_Lines_KeepChompedScalarWithTrailingBlankLines_IncludesTheBlankLines`,
`BlockScalarContent_Lines_BlankLineInside_IsContent`,
`BlockScalarContent_Lines_NestedAndSeveralScalars_ReturnsAllContentLines`, and
`BlockScalarContent_Lines_HeaderWithIndicatorAndComment_IsNotContent`.

**Scalar of a line**: A content line gives its scalar, also a second scalar and the blank line of a keep-chomped scalar;
a line that is not content, or a text without a block scalar, gives none. Tested by
`BlockScalarContent_TokenOf_ContentLine_ReturnsTheScalar`, `BlockScalarContent_TokenOf_NotContentLine_ReturnsNull`,
`BlockScalarContent_TokenOf_SecondScalar_ReturnsThatScalar`,
`BlockScalarContent_TokenOf_TrailingBlankLineOfKeepChompedScalar_ReturnsTheScalar`, and
`BlockScalarContent_TokenOf_NoBlockScalar_ReturnsNull`.

**Null arguments**: Tested by `FixEdits_RemoveMarker_NullArguments_ThrowArgumentNullException`,
`FixEdits_Reindent_NullArguments_ThrowArgumentNullException`,
`FixEdits_WithReindent_NullArguments_ThrowArgumentNullException`,
`BlockScalarContent_Lines_NullDocument_ThrowsArgumentNullException`, and
`BlockScalarContent_TokenOf_NullDocument_ThrowsArgumentNullException`.
