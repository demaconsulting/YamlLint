### MappingEntryLayout

#### Verification Approach

`MappingEntryLayout` is verified with unit tests in `MappingEntryLayoutTests.cs`. The unit depends on the document, its
token view, and `MappingKeyReader`, which are real in the tests, so no mocking is used. The tests read the layout of
small documents and assert on the offsets, and apply the returned edits with `TextEditor` to check the resulting text.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- The entries of a block mapping occupy the lines from their key to the end of their value, with the comments in them
  and the terminator of the last line, including a last line without a terminator.
- The comment lines directly above a key and the deeper comment lines directly below an entry are attached to their
  entries, and blank lines and detached comments stay between the entries.
- The first entry that shares its line is recognized, and the entries of a flow mapping span from the key to the end of
  the value.
- A mapping without entries has no layout.
- A new order moves entries with their leading comments and keeps blank lines, indentation, and the end of the text in
  place, replaces only the positions that change, and gives no edit for the same order; flow entries swap their spans.
- `null` arguments are rejected.

#### Test Scenarios

**MappingEntryLayout_Read_BlockMapping_EntriesOccupyTheirLines**: Each entry spans its line, and the second position
starts after the terminator of the first. This scenario is tested by
`MappingEntryLayout_Read_BlockMapping_EntriesOccupyTheirLines`.

**MappingEntryLayout_Read_Comments_AreAttachedToTheirEntries**: A deeper comment ends the entry above it, and the
leading comment starts after the blank line. This scenario is tested by
`MappingEntryLayout_Read_Comments_AreAttachedToTheirEntries`.

**MappingEntryLayout_Read_NestedValueAndEndOfText_EntryCoversAllItsLines**: The entry covers a nested mapping with a
comment, and the last line at the end of the text has an empty terminator. This scenario is tested by
`MappingEntryLayout_Read_NestedValueAndEndOfText_EntryCoversAllItsLines`.

**MappingEntryLayout_Read_FirstEntryAfterAHyphen_SharesItsLine**: The first entry of a mapping in a sequence starts
after the hyphen. This scenario is tested by `MappingEntryLayout_Read_FirstEntryAfterAHyphen_SharesItsLine`.

**MappingEntryLayout_Read_FlowMapping_EntriesSpanKeyToValueEnd**: The commas and blanks are outside the entries of a
flow mapping. This scenario is tested by `MappingEntryLayout_Read_FlowMapping_EntriesSpanKeyToValueEnd`.

**MappingEntryLayout_Read_MappingWithoutEntries_ReturnsNull**: An empty flow mapping has no layout. This scenario is
tested by `MappingEntryLayout_Read_MappingWithoutEntries_ReturnsNull`.

**MappingEntryLayout_Reorder_BlockMapping_MovesEntriesAndKeepsBlankLines**: The entries swap places with their comments,
and the blank line stays in the middle. This scenario is tested by
`MappingEntryLayout_Reorder_BlockMapping_MovesEntriesAndKeepsBlankLines`.

**MappingEntryLayout_Reorder_SameOrderOrPartOfIt_ReplacesOnlyWhatChanges**: The same order gives no edit, and a swap of
the last two entries replaces only their positions. This scenario is tested by
`MappingEntryLayout_Reorder_SameOrderOrPartOfIt_ReplacesOnlyWhatChanges`.

**MappingEntryLayout_Reorder_LastEntryWithoutLineBreak_KeepsTheEndOfTheText**: The terminators stay with the positions,
so the text still ends without a line break. This scenario is tested by
`MappingEntryLayout_Reorder_LastEntryWithoutLineBreak_KeepsTheEndOfTheText`.

**MappingEntryLayout_Reorder_FlowMapping_SwapsTheSpansOfTheEntries**: The comma and the comment between the entries of a
flow mapping stay in place. This scenario is tested by
`MappingEntryLayout_Reorder_FlowMapping_SwapsTheSpansOfTheEntries`.

**MappingEntryLayout_NullArguments_ThrowArgumentNullException**: Each null argument is named. This scenario is tested by
`MappingEntryLayout_NullArguments_ThrowArgumentNullException`.
