### UnifiedDiff

#### Verification Approach

`UnifiedDiff` is verified with unit tests in `UnifiedDiffTests.cs`. The unit is pure: it works on two strings, so
nothing is mocked. The tests build numbered texts, change chosen lines, and assert on the exact text of the diff, the
number of hunks, or the markers; three tests go through `FixedFile` and `YamlFixer.FixText` to prove the diff of a real
fix.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- Equal texts give the empty string; the header has the path twice; each change has three lines of context, as far as
  the text has them; changes at most six lines apart are one hunk, and changes seven lines apart are two.
- Insertions and deletions at the start, the middle, and the end, and for an empty text, are shown correctly, with
  removals before additions.
- A last line without a terminator is marked, also when it is unchanged; a change of the line ending is a changed line.
- A text with very many changed lines is shown as one block of removed and one of added lines, and the same input gives
  the same diff.

#### Test Scenarios

**Equal texts**: Equal texts and two empty texts give the empty string. Tested by
`UnifiedDiff_Create_EqualTexts_ReturnsEmptyString` and `UnifiedDiff_Create_BothTextsEmpty_ReturnsEmptyString`.

**Header and context**: The path is in both header lines, one changed line shows three lines of context, and a change
near the edges shows only the lines that exist. Tested by `UnifiedDiff_Create_Path_IsUsedInBothHeaderLines`,
`UnifiedDiff_Create_OneChangedLine_ShowsThreeLinesOfContext`, and
`UnifiedDiff_Create_ChangeNearTheEdges_ContextStopsAtTheText`.

**Hunks**: Two distant changes are two hunks, changes six lines apart are merged, and changes seven lines apart are two
hunks. Tested by `UnifiedDiff_Create_TwoDistantChanges_ShowsTwoHunks`,
`UnifiedDiff_Create_ChangesSixLinesApart_AreMergedIntoOneHunk`, and
`UnifiedDiff_Create_ChangesSevenLinesApart_AreTwoHunks`.

**Kinds of change**: Adjacent changed lines show removals before additions; insertions and deletions at the start, in
the middle, and at the end, and the diffs against an empty text, are shown. Tested by
`UnifiedDiff_Create_SeveralAdjacentChangedLines_ShowsRemovalsBeforeAdditions`,
`UnifiedDiff_Create_InsertionInTheMiddle_ShowsAddition`,
`UnifiedDiff_Create_InsertionAtStart_ShowsAdditionBeforeContext`,
`UnifiedDiff_Create_InsertionAtEnd_ShowsAdditionAfterContext`,
`UnifiedDiff_Create_DeletionAtStart_ShowsRemovalBeforeContext`,
`UnifiedDiff_Create_DeletionAtEnd_ShowsRemovalAfterContext`, `UnifiedDiff_Create_ModifiedTextEmpty_ShowsOnlyRemovals`,
and `UnifiedDiff_Create_OriginalTextEmpty_ShowsOnlyAdditions`.

**No newline at end of file**: An added or a removed final line break, and a common last line without a terminator, are
marked. Tested by `UnifiedDiff_Create_FinalNewlineAdded_MarksTheOldLineWithoutNewline`,
`UnifiedDiff_Create_FinalNewlineRemoved_MarksTheNewLineWithoutNewline`, and
`UnifiedDiff_Create_CommonLastLineWithoutNewline_IsMarkedAsContext`.

**Line endings**: CRLF against LF shows every line as changed, and one changed ending shows only that line. Tested by
`UnifiedDiff_Create_CrlfVersusLf_ShowsEveryLineAsChanged` and
`UnifiedDiff_Create_OneLineEndingChanged_ShowsOnlyThatLine`.

**Large changes and determinism**: A middle at the limit is compared line by line, above the limit it is one removal
block and one addition block, the common ends keep their context, and the same input gives the same diff. Tested by
`UnifiedDiff_Create_MiddleAtTheLimit_FindsCommonLine`,
`UnifiedDiff_Create_MiddleAboveTheLimit_ShowsOneRemovalBlockAndOneAdditionBlock`,
`UnifiedDiff_Create_FallbackWithCommonEnds_KeepsContextAroundTheBlocks`, and
`UnifiedDiff_Create_SameInputTwice_GivesSameDiff`.

**Through the fixer and arguments**: The diff of a fixed file and of a fixed text shows the display path and the change,
and is empty for an unchanged file; null arguments are rejected. Tested by
`UnifiedDiff_ThroughFixedFile_ShowsDisplayPathAndChange`, `UnifiedDiff_ThroughFixedFile_Unchanged_IsEmpty`,
`UnifiedDiff_ThroughFixText_ShowsTheFix`, and `UnifiedDiff_Create_NullArguments_ThrowArgumentNullException`.
