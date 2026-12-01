### MappingKeyReader

#### Verification Approach

`MappingKeyReader` is verified with unit tests in `MappingKeyReaderTests.cs`. The reader depends on the token view of a
document, which is real in the tests, so no mocking is used. The tests build documents with the `Yaml` helper where line
endings matter, read their mappings, and assert on the keys, the token indexes, and the kinds of the tokens at those
indexes.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- Block and flow mappings are listed in the order in which they start, with the keys of their entries in order and the
  extent of the mapping.
- An entry ends at the key token of the next entry, at the comma that follows it in a flow mapping, or at the end of the
  mapping, whatever its value holds.
- Plain, quoted, and explicit keys have their decoded value; a key with an anchor or a tag, an alias, or a collection
  has no key text and is still an entry.
- The pairs of a flow sequence are not mappings, and text without a mapping has none.
- A mapping that a syntax error leaves open ends at the number of checked tokens; line feed and carriage return line
  feed endings give the same keys; and a `null` token view is rejected.

#### Test Scenarios

**MappingKeyReader_Read_BlockMapping_ReturnsKeysInOrderAndExtent**: A block mapping is read with its keys in order, and
that the tokens of the mapping are its extent. This scenario is tested by
`MappingKeyReader_Read_BlockMapping_ReturnsKeysInOrderAndExtent`.

**MappingKeyReader_Read_FlowMapping_EntriesEndBeforeTheComma**: A flow mapping is read, and that the comma that follows
an entry is not part of it. This scenario is tested by `MappingKeyReader_Read_FlowMapping_EntriesEndBeforeTheComma`.

**MappingKeyReader_Read_EntryWithNestedValue_EndsAtTheNextKey**: The entry ends where the next entry starts, whatever
the value of the entry holds. This scenario is tested by `MappingKeyReader_Read_EntryWithNestedValue_EndsAtTheNextKey`.

**MappingKeyReader_Read_KeyThatIsNotAPlainScalar_HasNoKeyText**: A key that is not a scalar that directly follows the
key token has no key text. This scenario is tested by `MappingKeyReader_Read_KeyThatIsNotAPlainScalar_HasNoKeyText`.

**MappingKeyReader_Read_QuotedAndExplicitKeys_UseTheDecodedValue**: Quoted and explicit keys are keys with their decoded
value. This scenario is tested by `MappingKeyReader_Read_QuotedAndExplicitKeys_UseTheDecodedValue`.

**MappingKeyReader_Read_PairsInFlowSequence_AreNotMappings**: The single pairs of a flow sequence are not mappings. This
scenario is tested by `MappingKeyReader_Read_PairsInFlowSequence_AreNotMappings`.

**MappingKeyReader_Read_SequencesAndDocuments_ListsEveryMappingInStartOrder**: Mappings in a sequence, in several
documents, and nested are all listed outer before inner. This scenario is tested by
`MappingKeyReader_Read_SequencesAndDocuments_ListsEveryMappingInStartOrder`.

**MappingKeyReader_Read_NoMapping_ReturnsNothing**: A text without a mapping has none. This scenario is tested by
`MappingKeyReader_Read_NoMapping_ReturnsNothing`.

**MappingKeyReader_Read_ScannerFailure_OpenMappingEndsAtTheCheckedTokens**: A mapping that a syntax error leaves open
ends where the checked tokens end. This scenario is tested by
`MappingKeyReader_Read_ScannerFailure_OpenMappingEndsAtTheCheckedTokens`.

**MappingKeyReader_Read_CrlfAndLf_GiveSameKeys**: The entries are the same for line feed and carriage return line feed
endings. This scenario is tested by `MappingKeyReader_Read_CrlfAndLf_GiveSameKeys`.

**MappingKeyReader_Read_NullStream_ThrowsArgumentNullException**: The reader rejects a null token view. This scenario is
tested by `MappingKeyReader_Read_NullStream_ThrowsArgumentNullException`.
