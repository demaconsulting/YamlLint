### KeyDuplicatesRule

#### Verification Approach

`KeyDuplicatesRule` is verified with unit tests in `KeyDuplicatesRuleTests.cs`. The rule depends on `SourceDocument`
(with its token view), `MappingKeyReader`, and `OptionReader`, which are real in the tests, so no mocking is used. The
tests build documents with the `Yaml` helper where line endings and a missing final line feed matter, create the rule
through its descriptor, and assert on the findings. The expected findings are the output of yamllint 1.38 for the same
texts, which was compared with the tool on those texts and on thousands of generated documents. Directive comments are
applied by the linting engine and are verified in its tests.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- A key that a block or flow mapping already has is reported at its first character with the message `duplication of key
  "NAME" in mapping`, and every repeat is reported.
- Keys are compared by their decoded value; keys with an anchor or a tag, aliases, collections, the pairs of a flow
  sequence, keys of different mappings and documents, and text without a mapping are not reported.
- A repeated merge key is allowed by default and reported with `forbid-duplicated-merge-keys: true`; other repeated keys
  are always reported.
- The finder gives each repeat with the first entry of the key and the token indexes of both entries.
- The option accepts a boolean only, an unknown option and an invalid one are reported together, and the defaults apply
  when no option is set.
- Line feed and carriage return line feed endings, a missing final line break, astral characters, and several documents
  give the expected findings.
- A syntax error does not stop the rule from checking the text before it, and `null` arguments are rejected.

#### Test Scenarios

**KeyDuplicatesRule_Check_RepeatedKey_ReportsAtTheRepeatedKey**: A key that a mapping repeats is reported at the
repeated key. This scenario is tested by `KeyDuplicatesRule_Check_RepeatedKey_ReportsAtTheRepeatedKey`.

**KeyDuplicatesRule_Check_KeyThreeTimes_ReportsEachRepeat**: Every repeat of a key is reported, not only the first. This
scenario is tested by `KeyDuplicatesRule_Check_KeyThreeTimes_ReportsEachRepeat`.

**KeyDuplicatesRule_Check_DifferentKeys_ReportsNothing**: Keys that are not the same are not reported. This scenario is
tested by `KeyDuplicatesRule_Check_DifferentKeys_ReportsNothing`.

**KeyDuplicatesRule_Check_RepeatedMergeKeyByDefault_ReportsNothing**: A repeated merge key is allowed by default. This
scenario is tested by `KeyDuplicatesRule_Check_RepeatedMergeKeyByDefault_ReportsNothing`.

**KeyDuplicatesRule_Check_RepeatedMergeKeyForbidden_ReportsTheRepeat**: The option `forbid-duplicated-merge-keys`
reports a repeated merge key. This scenario is tested by
`KeyDuplicatesRule_Check_RepeatedMergeKeyForbidden_ReportsTheRepeat`.

**KeyDuplicatesRule_Check_MergeKeyOncePerMapping_ReportsNothingWhenForbidden**: The option does not report a merge key
that appears once per mapping or once in a list. This scenario is tested by
`KeyDuplicatesRule_Check_MergeKeyOncePerMapping_ReportsNothingWhenForbidden`.

**KeyDuplicatesRule_Check_RepeatedMergeKeyOptionFalse_ReportsNothing**: The option set to `false` behaves like the
default. This scenario is tested by `KeyDuplicatesRule_Check_RepeatedMergeKeyOptionFalse_ReportsNothing`.

**KeyDuplicatesRule_Check_MergeKeysAllowed_StillReportsOtherKeys**: Other repeated keys are still reported when merge
keys are allowed. This scenario is tested by `KeyDuplicatesRule_Check_MergeKeysAllowed_StillReportsOtherKeys`.

**KeyDuplicatesRule_Check_CrlfAndLf_GiveSameFindings**: Carriage return line feed endings give the same findings as line
feed endings. This scenario is tested by `KeyDuplicatesRule_Check_CrlfAndLf_GiveSameFindings`.

**KeyDuplicatesRule_Check_NoFinalLineBreak_ReportsLikeWithOne**: A text without a final line break is checked like one
with it. This scenario is tested by `KeyDuplicatesRule_Check_NoFinalLineBreak_ReportsLikeWithOne`.

**KeyDuplicatesRule_Check_AstralCharacterBeforeKey_ReportsCodePointColumn**: The column counts code points, so that an
astral character does not shift a finding. This scenario is tested by
`KeyDuplicatesRule_Check_AstralCharacterBeforeKey_ReportsCodePointColumn`.

**KeyDuplicatesRule_Check_SeveralDocuments_ChecksEachOne**: Every document of a stream is checked, and that keys of
different documents are not the same mapping. This scenario is tested by
`KeyDuplicatesRule_Check_SeveralDocuments_ChecksEachOne`.

**KeyDuplicatesRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError**: A syntax error does not stop the rule from
checking the text before it. This scenario is tested by
`KeyDuplicatesRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError`.

**KeyDuplicatesRule_Check_FailureBeforeContent_ReportsNothing**: A failure before any token was settled leaves nothing
to check and does not throw. This scenario is tested by `KeyDuplicatesRule_Check_FailureBeforeContent_ReportsNothing`.

**KeyDuplicatesRule_FindDuplicates_RepeatedKey_ReturnsEntriesWithSpans**: The entries that a fixer needs are found with
their token spans. This scenario is tested by `KeyDuplicatesRule_FindDuplicates_RepeatedKey_ReturnsEntriesWithSpans`.

**KeyDuplicatesRule_FindDuplicates_NullStream_ThrowsArgumentNullException**: The finder rejects a null token view. This
scenario is tested by `KeyDuplicatesRule_FindDuplicates_NullStream_ThrowsArgumentNullException`.

**KeyDuplicatesRule_Create_NoOptions_CreatesRuleWithId**: The rule has its identifier and is created from no options.
This scenario is tested by `KeyDuplicatesRule_Create_NoOptions_CreatesRuleWithId`.

**KeyDuplicatesRule_Create_OptionOfWrongKind_ReportsOptionProblem**: A value of the wrong kind is reported with the
option name and no rule is created. This scenario is tested by
`KeyDuplicatesRule_Create_OptionOfWrongKind_ReportsOptionProblem`.

**KeyDuplicatesRule_Create_UnknownAndInvalidOptions_AreReportedTogether**: An unknown option is reported together with
an invalid one. This scenario is tested by `KeyDuplicatesRule_Create_UnknownAndInvalidOptions_AreReportedTogether`.

**KeyDuplicatesRule_Check_NullDocument_ThrowsArgumentNullException**: A null document is rejected when the rule is
called, not when the findings are read. This scenario is tested by
`KeyDuplicatesRule_Check_NullDocument_ThrowsArgumentNullException`.
