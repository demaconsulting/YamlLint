### FixableRule

#### Verification Approach

The data types of the fixable rule contract are verified with unit tests in `RuleFixTests.cs`, `TextEditTests.cs`, and
`FixContextTests.cs`. They are plain values, so nothing is mocked: the tests create fixes, edits, and contexts, and
documents with `SourceDocument.Create`, and assert on the values. The contract that a fixable rule has to keep (its
findings are those of `Check`, its edits apply to the text that was checked, its phase and relaxation are as declared)
is verified once for every rule, by the tests of the rule through the helper `RuleFixing`, which asserts the equality of
the findings of `Analyze` and `Check` for every analysis it makes, and by the test of the catalog that a rule states a
fixability exactly when it implements the contract. The behavior of the engine that uses the contract is verified in
*DocumentFixer*.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- A fix with edits is fixable, a fix without edits is not, and the edits keep their order.
- The edit factories give the range and the replacement that they are named for; `ConflictsWith` follows the definition
  for every combination of insertions and replacements, including touching ranges.
- The context has a line feed for a document without a line break, and otherwise the terminator of the first line that
  has one; a lone carriage return is not a terminator.
- The phases order as content, layout, wrapping; the relaxations (key order and YAML 1.2 values) combine as flags; none
  is the default fixability. The safety of the fixes of a rule is stated by the descriptor and verified in
  *RuleCatalog*.

#### Test Scenarios

**Fix with edits**: A fix with edits is fixable, one without is not, the factories keep the finding and the edits in
their order. Tested by `RuleFix_IsFixable_WithEdits_IsTrue`, `RuleFix_IsFixable_WithoutEdits_IsFalse`,
`RuleFix_Unfixable_Finding_KeepsFindingWithoutEdits`, `RuleFix_Of_Edits_KeepsFindingAndEditsInOrder`, and
`RuleFix_Of_NoEdits_IsNotFixable`.

**Fix keeps its own edits**: A fix keeps a read-only copy of the edits it was created with, whether from a list or an
array, so that changing the original afterwards does not change the fix, and missing edits are rejected. Tested by
`RuleFix_Constructor_Edits_AreSnapshotOfTheCollectionPassed`, `RuleFix_Of_Array_AreSnapshotOfTheArrayPassed`, and
`RuleFix_Constructor_NullEdits_ThrowsArgumentNullException`.

**Edit values**: The constructor keeps its values, the end is the sum of the start and the length, and the insertion,
deletion, and replacement have the range and text they are named for. Tested by `TextEdit_Constructor_Values_AreKept`,
`TextEdit_End_StartAndLength_IsTheSum`, `TextEdit_Insert_OffsetAndText_IsEmptyRangeWithTheText`,
`TextEdit_Delete_Range_IsRangeWithEmptyReplacement`, `TextEdit_Delete_EmptyRange_HasNoLength`, and
`TextEdit_Replace_Range_IsRangeWithTheText`.

**Edit conflicts**: A truth table of all combinations of insertions and replacements, two insertions at one offset with
any text, and an edit with itself. Tested by `TextEdit_ConflictsWith_TruthTable_MatchesTheDefinition`,
`TextEdit_ConflictsWith_TwoInsertionsAtOneOffset_ConflictsWhateverTheTexts`, and
`TextEdit_ConflictsWith_SameEdit_Conflicts`.

**Enumerations**: The phases sort as content, layout, wrapping; the relaxations (key order and YAML 1.2 values) are
distinct flags that combine; none is
the default fixability and partial lies between none and full. Tested by
`FixPhase_Order_ContentBeforeLayoutBeforeWrapping`, `DataRelaxation_Flags_AreDistinctAndCombine`, and
`RuleFixability_Values_DefaultIsNoneAndCoverageGrows`.

**Context**: The default context has a line feed and is shared; a document without a terminator, the empty document, and
a document with only a lone carriage return get a line feed; the first terminator of a document is used, and a rule
writes it into the line that it adds; a null document is rejected. Tested by `FixContext_Default_NewLine_IsLineFeed`,
`FixContext_Default_Twice_IsTheSameInstance`, `FixContext_For_NoTerminator_UsesLineFeed`,
`FixContext_For_EmptyDocument_UsesLineFeed`, `FixContext_For_LoneCarriageReturnOnly_UsesLineFeed`,
`FixContext_For_TerminatedLines_UsesTheFirstTerminator`, `FixContext_Constructor_NewLine_IsKept`,
`FixContext_For_UsedByRule_WritesTheDocumentsTerminator`, `FixContext_MaxLineLength_DefaultAndGiven_AreKept`,
`FixContext_For_WithLimit_KeepsLimitAndTerminator`, `FixContext_For_WithoutLimitOrWithNullDocument_IsUnlimitedOrThrows`,
and `FixContext_For_NullDocument_ThrowsArgumentNullException`.

**Limits and unsafe fixes in the context**: The default context and the context of a document without them have no
limit for blank lines and no unsafe fixes; a context created with them keeps them, with the terminator of the document.
Tested by `FixContext_Default_IsSafeAndUnlimited` and `FixContext_For_UnsafeFixesAndMaxEmptyLines_AreCarried`.

**Reason and safety of a fix**: An unfixable fix with a reason keeps the reason and has no edits, and a null reason is
rejected; a fix is safe and has no reason by default, and a copy can be marked unsafe with the same edits. Tested by
`RuleFix_Unfixable_WithReason_KeepsReasonAndHasNoEdits` and `RuleFix_Safety_DefaultsToSafeAndCanBeSetPerFix`.

**Fixes keep the style of a scalar**: The line-based rules never change how a scalar is written: over a collection of
documents and settings every scalar has the same style after fixing, and a literal or folded block with trailing spaces,
blank lines inside it, or no final line break is left as it is and refused with a reason, while the spaces of its header
line and the blank lines after a clipped block are fixed. Tested by
`FixInvariant_FixText_DocumentWithSettings_KeepsDataAndIsIdempotent`,
`TrailingSpacesRule_Fix_LiteralAndFoldedBlocks_AreRefusedAndKeepTheirStyle`,
`EmptyLinesRule_Fix_BlankLinesInsideScalar_AreRefusedAndReported`, and
`NewLineAtEndOfFileRule_Fix_BlockScalarAtEndOfText_IsRefusedAndReported`.

**Fallback of a fix**: A fix has no fallback by default, also as a default value; the fallback it is given is a
read-only snapshot that a later change of the collection does not change; a null fallback is rejected. Tested by
`RuleFix_Fallback_IsASnapshotAndEmptyByDefault`.
