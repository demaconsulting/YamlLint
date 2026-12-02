### TextEditor

#### Verification Approach

`TextEditor` is verified with unit tests in `TextEditorTests.cs`. The unit is pure: it works on a string and on
`TextEdit` values, which are created in the tests, so nothing is mocked. The tests build texts and edits by offset, call
`TryAdd` and `Apply`, and assert on the accepted edits, the result, or the exception.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- Edits are applied independently of their order, at the start, the middle, and the end of a text, and in an empty text;
  edits that touch each other are applied.
- Edits that overlap, an insertion inside a replacement, two insertions at one offset, and an edit outside the text are
  rejected by `Apply` with an argument exception.
- `TryAdd` accepts disjoint, adjacent, and touching edits in text order, rejects every kind of conflict, and accepts all
  edits of a fix or none.
- `IsNoOp` is true exactly when the replaced characters already are the replacement.

#### Test Scenarios

**Applying**: Edits in any order give the same text, no edits give the text, and the insertion at the start and the end,
into an empty text, the deletion, and the replacement of the whole text work. Tested by
`TextEditor_Apply_EditsInAnyOrder_GiveTheSameText`, `TextEditor_Apply_NoEdits_ReturnsTheText`,
`TextEditor_Apply_InsertionAtStart_PrependsText`, `TextEditor_Apply_InsertionAtEnd_AppendsText`,
`TextEditor_Apply_InsertionIntoEmptyText_GivesTheInsertedText`, `TextEditor_Apply_Deletion_RemovesCharacters`,
`TextEditor_Apply_ReplacementOfWholeText_GivesReplacement`, and `TextEditor_Apply_EditsCollectedByEditor_AreApplied`.

**Neighbors**: An insertion that touches a replacement stays outside of it, and adjacent replacements are both applied.
Tested by `TextEditor_Apply_InsertionTouchingReplacement_KeepsInsertionOutsideOfReplacement` and
`TextEditor_Apply_AdjacentReplacements_AreBothApplied`.

**Boundaries when applying**: An edit that starts at the start of the text, ends exactly at its end, or inserts at its
end is applied. Tested by `TextEditor_Apply_EditAtTheBoundaries_IsApplied`.

**Rejected edits when applying**: An edit with a negative start or length, one that starts or ends behind the text
(including starts and lengths whose sum overflows), overlapping edits, insertions at one offset, and an insertion inside
a replacement throw an argument exception. Tested by
`TextEditor_Apply_EditOutsideTheText_ThrowsArgumentException`,
`TextEditor_Apply_OverlappingEdits_ThrowsArgumentException`,
`TextEditor_Apply_InsertionsAtSameOffset_ThrowsArgumentException`, and
`TextEditor_Apply_InsertionInsideReplacement_ThrowsArgumentException`.

**Collecting without conflict**: Disjoint edits, no edits, adjacent replacements, insertions at different offsets, an
insertion that touches a replacement, and many accepted edits are handled. Tested by
`TextEditor_TryAdd_DisjointEdits_AcceptsAllInTextOrder`, `TextEditor_TryAdd_NoEdits_AcceptsAndAddsNothing`,
`TextEditor_TryAdd_AdjacentReplacements_AcceptsBoth`, `TextEditor_TryAdd_InsertionsAtDifferentOffsets_AcceptsBoth`,
`TextEditor_TryAdd_InsertionTouchingReplacement_AcceptsBoth`, and
`TextEditor_TryAdd_ManyAcceptedEdits_FindsConflictWithAnyOfThem`.

**Collecting with conflicts**: Overlapping replacements, a replacement inside or around another edit, identical
replacements, insertions at one offset, an insertion inside a replacement, and a replacement around an insertion are
rejected. Tested by `TextEditor_TryAdd_OverlappingReplacements_RejectsTheLaterFix`,
`TextEditor_TryAdd_ReplacementInsideReplacement_Rejects`,
`TextEditor_TryAdd_ReplacementSurroundingAcceptedEdit_Rejects`, `TextEditor_TryAdd_IdenticalReplacements_Rejects`,
`TextEditor_TryAdd_InsertionsAtSameOffset_Rejects`, `TextEditor_TryAdd_InsertionInsideReplacement_Rejects`, and
`TextEditor_TryAdd_ReplacementAroundInsertion_Rejects`.

**All or none**: A fix whose edits conflict with each other is rejected whole, and a fix whose last edit conflicts with
an accepted edit adds none of its edits. Tested by
`TextEditor_TryAdd_EditsOfOneFixConflict_RejectsWholeFixAndAddsNothing` and
`TextEditor_TryAdd_LastEditConflictsWithAccepted_AddsNoneOfTheFix`.

**No-op edits**: An edit that replaces characters by themselves, an empty insertion, changing edits, a replacement of
another length, and an edit outside the text are classified. Tested by
`TextEditor_IsNoOp_ReplacementEqualToText_ReturnsTrue`, `TextEditor_IsNoOp_EmptyInsertion_ReturnsTrue`,
`TextEditor_IsNoOp_ChangingEdits_ReturnFalse`, `TextEditor_IsNoOp_ReplacementOfOtherLength_ReturnsFalse`, and
`TextEditor_IsNoOp_EditOutsideTheText_ReturnsFalse`.

**Null arguments**: Null arguments are rejected. Tested by `TextEditor_TryAdd_NullEdits_ThrowsArgumentNullException`,
`TextEditor_Apply_NullArguments_ThrowArgumentNullException`, and
`TextEditor_IsNoOp_NullText_ThrowsArgumentNullException`.
