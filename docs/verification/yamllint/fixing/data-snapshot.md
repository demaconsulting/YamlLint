### DataSnapshot

#### Verification Approach

`DataSnapshot` is verified with unit tests in `DataSnapshotTests.cs`. The unit depends on YamlDotNet and on
`ScalarResolver`, both real. Each test reads two YAML texts with `TryRead` and asserts on `IsEquivalentTo` with a
relaxation, or reads a text and asserts on the result. The pairs of texts are chosen so that each differs from the other
in exactly one respect, which shows that this respect, and no other, decides the comparison.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- Texts that differ only in comments, styles, spacing, or document markers are equivalent; texts whose values, keys,
  node kinds, tags, documents, or aliases differ are not.
- Spellings of one value are equivalent under YAML 1.1 and under YAML 1.2, and a plain scalar differs from a quoted one
  of another type; a value that is text under one schema and another type under the other differs when it is unquoted.
- Anchors that are renamed together with their aliases are equivalent, and anchors do not cross documents.
- The key order is data unless the key order relaxation is given; with the YAML 1.2 values relaxation only the YAML 1.2
  reading may differ; a removed duplicate key is never equivalent, with any relaxation.
- The empty text reads as no documents, and a text with a syntax error reads as `null`.

#### Test Scenarios

**Same data**: The same text, and texts that differ only in what a loader does not see, are equivalent. Tested by
`DataSnapshot_IsEquivalentTo_SameText_ReturnsTrue` and
`DataSnapshot_IsEquivalentTo_DifferenceNotSeenByLoader_ReturnsTrue`.

**Different data**: Changed data, different values, a different number of documents, and swapped documents are not
equivalent. Tested by `DataSnapshot_IsEquivalentTo_ChangedData_ReturnsFalse`,
`DataSnapshot_IsEquivalentTo_DifferentValues_ReturnsFalse`,
`DataSnapshot_IsEquivalentTo_DifferentNumberOfDocuments_ReturnsFalse`, and
`DataSnapshot_IsEquivalentTo_DocumentsSwapped_ReturnsFalse`.

**Scalar values**: Spellings of one value and the empty and null spellings are equivalent, a plain scalar of another
type differs from a quoted one, timestamps are compared by their text, and a value that is the same under both schemas
is equivalent while unquoting a value that is another type under one schema is not. Tested by
`DataSnapshot_IsEquivalentTo_SpellingsOfOneValue_ReturnsTrue`,
`DataSnapshot_IsEquivalentTo_EmptyValueAndNullSpellings_ReturnsTrue`,
`DataSnapshot_IsEquivalentTo_PlainScalarOfOtherTypeVersusQuoted_ReturnsFalse`,
`DataSnapshot_IsEquivalentTo_Timestamps_AreComparedByText`,
`DataSnapshot_IsEquivalentTo_SameValueUnderBothSchemas_ReturnsTrue`, and
`DataSnapshot_IsEquivalentTo_UnquotingChangesAValueUnderOneSchema_ReturnsFalse`.

**Tags**: A changed tag is a different value and the same tag is equivalent. Tested by
`DataSnapshot_IsEquivalentTo_TagChanged_ReturnsFalse` and `DataSnapshot_IsEquivalentTo_SameTag_ReturnsTrue`.

**Anchors and aliases**: A renamed anchor with its aliases, a renamed duplicate anchor, and anchors in different
documents are equivalent; an alias that is replaced by a copy or refers to another node is not, and an alias is
compared by the content that it refers to. Tested by
`DataSnapshot_IsEquivalentTo_AnchorRenamedWithAliases_ReturnsTrue`,
`DataSnapshot_IsEquivalentTo_DuplicateAnchorRenamed_ReturnsTrue`,
`DataSnapshot_IsEquivalentTo_AnchorsDoNotCrossDocuments_ReturnsTrue`,
`DataSnapshot_IsEquivalentTo_AliasReplacedByCopy_ReturnsFalse`,
`DataSnapshot_IsEquivalentTo_AliasRetargeted_ReturnsFalse`, and
`DataSnapshot_IsEquivalentTo_AnchorRenamedOrAliasContentChanged_FollowsTheContent`.

**Key order**: Reordered keys are different without the relaxation and equivalent with it, which still compares values
and sequences. Tested by `DataSnapshot_IsEquivalentTo_KeyOrderChangedWithoutRelaxation_ReturnsFalse`,
`DataSnapshot_IsEquivalentTo_KeyOrderChangedWithKeyOrderRelaxation_ReturnsTrue`, and
`DataSnapshot_IsEquivalentTo_KeyOrderRelaxation_StillComparesValuesAndSequences`.

**YAML 1.2 values**: A value whose YAML 1.1 reading is kept and whose YAML 1.2 reading changed is different without the
YAML 1.2 values relaxation and equivalent with it, and the relaxation still compares the YAML 1.1 data. Tested by
`DataSnapshot_IsEquivalentTo_YamlOneOneValueKeptYamlOneTwoChanged_OnlyWithYaml12ValuesRelaxation` and
`DataSnapshot_IsEquivalentTo_Yaml12ValuesRelaxation_StillComparesTheYamlOneOneData`.

**Duplicate keys**: Every occurrence of a duplicate key is kept, so removing one is different with every relaxation.
Tested by `DataSnapshot_IsEquivalentTo_DuplicateKeyRemoved_ReturnsFalseWithEveryRelaxation`.

**Merge key and reading**: The merge key differs from other keys, the empty text reads as no documents, a text with a
syntax error reads as `null`, and null arguments are rejected. Tested by
`DataSnapshot_IsEquivalentTo_MergeKey_IsDifferentFromOtherKeys`, `DataSnapshot_TryRead_EmptyText_ReadsNoDocuments`,
`DataSnapshot_TryRead_TextWithSyntaxError_ReturnsNull`, and `DataSnapshot_NullArguments_ThrowArgumentNullException`.

**Core tags and moved aliases**: A core tag that states what the scalar already is is the same data as the plain
spelling: under YAML 1.1 (`!!bool yes` and `yes`, with the YAML 1.2 values relaxation), and under both schemas when both
resolve the spelling alike (`!!bool true`, `!!int 10`, `!!str yes` and `'yes'`), but not for a spelling that only YAML
1.1 resolves (`!!bool yes` and `true`, `!!int 010` and `8`) without the relaxation; a tag that changes the type is not
equivalent; an alias is compared by what it
refers to, so moving entries around it keeps the data and putting it before its anchor does not. Tested by
`DataSnapshot_IsEquivalentTo_CoreTagThatStatesTheType_ReturnsTrue`,
`DataSnapshot_IsEquivalentTo_CoreTagUnderBothSchemas_FollowsTheSpelling`,
`DataSnapshot_IsEquivalentTo_CoreTagThatChangesTheType_ReturnsFalse`,
`DataSnapshot_IsEquivalentTo_EntriesMovedAroundAnAlias_ReturnsTrueWithKeyOrderRelaxation`, and
`DataSnapshot_IsEquivalentTo_AliasMovedBeforeItsAnchor_ReturnsFalse`.
