### KeyOrderingRule

#### Verification Approach

`KeyOrderingRule` is verified with unit tests in `KeyOrderingRuleTests.cs`. The rule depends on `SourceDocument` (with
its token view), `MappingKeyReader`, `OptionReader`, and `PatternSet`, which are real in the tests, so no mocking is
used. The expected findings are the output of yamllint 1.38 for the same texts, except for characters outside the Basic
Multilingual Plane, which the rule orders by code point as the documentation of yamllint says and which Python on
Windows orders by UTF-16 unit. Directive comments are applied by the linting engine and are verified in its tests.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- The fix sorts the entries of a mapping with their comments, keeps blank lines, indentation, and the end of the text in
  place, keeps ignored keys where they are, and the engine refuses a sort that would put an alias before its anchor.
  The fix is unsafe: it is applied only with the unsafe fixes.
- A key that sorts before the last key of its mapping that was in order is reported at its first character with the
  message `wrong ordering of key "NAME" in mapping`, and a key that is out of order does not become the key that later
  keys are compared with.
- Every mapping is checked on its own; keys in order, equal keys, keys with an anchor or a tag, aliases, collections,
  the pairs of a flow sequence, keys of different documents, and text without a mapping are not reported.
- Keys are ordered by Unicode code point: upper case before lower case, and characters outside the Basic Multilingual
  Plane after those of the plane; the comparison rejects `null`.
- A key that matches anywhere a pattern of `ignored-keys` is left out of the check, and by default no key is ignored.
- The finder gives each key out of order with its mapping and the key before it.
- `ignored-keys` accepts a list of valid regular expressions only, an unknown option and an invalid one are reported
  together, and the defaults apply when no option is set.
- Line feed and carriage return line feed endings, a missing final line break, astral characters, and several documents
  give the expected findings.
- A syntax error does not stop the rule from checking the text before it, and `null` arguments are rejected.

#### Test Scenarios

**KeyOrderingRule_Check_KeyOutOfOrder_ReportsAtTheKey**: A key that sorts before the key it follows is reported at that
key. This scenario is tested by `KeyOrderingRule_Check_KeyOutOfOrder_ReportsAtTheKey`.

**KeyOrderingRule_Check_KeyOutOfOrder_LaterKeysAreComparedWithTheLastKeyInOrder**: A key that is out of order is not the
key that later keys are compared with. This scenario is tested by
`KeyOrderingRule_Check_KeyOutOfOrder_LaterKeysAreComparedWithTheLastKeyInOrder`.

**KeyOrderingRule_Check_NestedMappings_ChecksEachMappingOnItsOwn**: Every mapping is checked on its own, nested and in a
sequence. This scenario is tested by `KeyOrderingRule_Check_NestedMappings_ChecksEachMappingOnItsOwn`.

**KeyOrderingRule_Check_KeysInOrderOrNotCompared_ReportsNothing**: Keys in order, equal keys, and keys that are not
compared are not reported. This scenario is tested by `KeyOrderingRule_Check_KeysInOrderOrNotCompared_ReportsNothing`.

**KeyOrderingRule_Check_Order_IsByCodePoint**: The order is by Unicode code point: upper case before lower case, and
accents last. This scenario is tested by `KeyOrderingRule_Check_Order_IsByCodePoint`.

**KeyOrderingRule_Check_AstralCharacter_SortsAfterBasicMultilingualPlane**: A character outside the Basic Multilingual
Plane sorts by code point, after the characters of the plane, which is different from the UTF-16 order. This scenario is
tested by `KeyOrderingRule_Check_AstralCharacter_SortsAfterBasicMultilingualPlane`.

**KeyOrderingRule_Compare_TwoKeys_OrdersByCodePoint**: Validates the comparison of two keys, including the empty key and
a prefix. This scenario is tested by `KeyOrderingRule_Compare_TwoKeys_OrdersByCodePoint`.

**KeyOrderingRule_Compare_NullKey_ThrowsArgumentNullException**: A null key is rejected by the comparison. This scenario
is tested by `KeyOrderingRule_Compare_NullKey_ThrowsArgumentNullException`.

**KeyOrderingRule_Check_IgnoredKeys_AreLeftOutOfTheCheck**: A key that an ignored pattern matches anywhere is left out
of the check. This scenario is tested by `KeyOrderingRule_Check_IgnoredKeys_AreLeftOutOfTheCheck`.

**KeyOrderingRule_Check_IgnoredKeyOutOfOrder_IsNotReported**: An ignored key that is out of order is not reported and
does not move the order. This scenario is tested by `KeyOrderingRule_Check_IgnoredKeyOutOfOrder_IsNotReported`.

**KeyOrderingRule_IsIgnored_NoPatterns_IsFalseForEveryKey**: The default is no ignored key. This scenario is tested by
`KeyOrderingRule_IsIgnored_NoPatterns_IsFalseForEveryKey`.

**KeyOrderingRule_IsIgnored_Pattern_MatchesAnywhereInTheKey**: A key is ignored when a pattern matches anywhere in it,
and not when none does. This scenario is tested by `KeyOrderingRule_IsIgnored_Pattern_MatchesAnywhereInTheKey`.

**KeyOrderingRule_IsIgnored_NullKey_ThrowsArgumentNullException**: A null key is rejected by the question about ignored
keys. This scenario is tested by `KeyOrderingRule_IsIgnored_NullKey_ThrowsArgumentNullException`.

**KeyOrderingRule_Check_CrlfAndLf_GiveSameFindings**: Carriage return line feed endings give the same findings as line
feed endings. This scenario is tested by `KeyOrderingRule_Check_CrlfAndLf_GiveSameFindings`.

**KeyOrderingRule_Check_NoFinalLineBreak_ReportsLikeWithOne**: A text without a final line break is checked like one
with it. This scenario is tested by `KeyOrderingRule_Check_NoFinalLineBreak_ReportsLikeWithOne`.

**KeyOrderingRule_Check_AstralCharacterBeforeKey_ReportsCodePointColumn**: The column counts code points, so that an
astral character does not shift a finding. This scenario is tested by
`KeyOrderingRule_Check_AstralCharacterBeforeKey_ReportsCodePointColumn`.

**KeyOrderingRule_Check_SeveralDocuments_ChecksEachOne**: Every document of a stream is checked on its own. This
scenario is tested by `KeyOrderingRule_Check_SeveralDocuments_ChecksEachOne`.

**KeyOrderingRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError**: A syntax error does not stop the rule from
checking the text before it. This scenario is tested by
`KeyOrderingRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError`.

**KeyOrderingRule_Check_FailureBeforeContent_ReportsNothing**: A failure before any token was settled leaves nothing to
check and does not throw. This scenario is tested by `KeyOrderingRule_Check_FailureBeforeContent_ReportsNothing`.

**KeyOrderingRule_FindViolations_KeyOutOfOrder_ReturnsMappingEntryAndPrevious**: The violations that a fixer needs carry
the mapping, the entry, and the key before it. This scenario is tested by
`KeyOrderingRule_FindViolations_KeyOutOfOrder_ReturnsMappingEntryAndPrevious`.

**KeyOrderingRule_FindViolations_NullStream_ThrowsArgumentNullException**: The finder rejects a null token view. This
scenario is tested by `KeyOrderingRule_FindViolations_NullStream_ThrowsArgumentNullException`.

**KeyOrderingRule_Create_NoOptions_CreatesRuleWithId**: The rule has its identifier and is created from no options. This
scenario is tested by `KeyOrderingRule_Create_NoOptions_CreatesRuleWithId`.

**KeyOrderingRule_Create_IgnoredKeysOfWrongKind_ReportsOptionProblem**: A value that is not a list of text is reported
with the option name. This scenario is tested by `KeyOrderingRule_Create_IgnoredKeysOfWrongKind_ReportsOptionProblem`.

**KeyOrderingRule_Create_InvalidPattern_ReportsOptionProblem**: A pattern that is not a valid regular expression is
reported with the option name. This scenario is tested by `KeyOrderingRule_Create_InvalidPattern_ReportsOptionProblem`.

**KeyOrderingRule_Create_EmptyList_IgnoresNothing**: An empty list of patterns is accepted and ignores nothing. This
scenario is tested by `KeyOrderingRule_Create_EmptyList_IgnoresNothing`.

**KeyOrderingRule_Create_UnknownAndInvalidOptions_AreReportedTogether**: An unknown option is reported together with an
invalid one. This scenario is tested by `KeyOrderingRule_Create_UnknownAndInvalidOptions_AreReportedTogether`.

**KeyOrderingRule_Check_NullDocument_ThrowsArgumentNullException**: A null document is rejected when the rule is called,
not when the findings are read. This scenario is tested by
`KeyOrderingRule_Check_NullDocument_ThrowsArgumentNullException`.

**KeyOrderingRule_Fix_UnorderedKeys_AreSortedWithTheirComments**: Block and flow mappings, nested and in sequences, with
comments, blank lines, nested values, block scalars, line endings, a missing final line break, and several documents,
are sorted with each entry keeping its comments and value, and the data is the same up to the order of the keys. This
scenario is tested by `KeyOrderingRule_Fix_UnorderedKeys_AreSortedWithTheirComments`.

**KeyOrderingRule_Fix_IgnoredKeys_KeepTheirPlace**: An ignored key stays between the keys that are sorted around it.
This scenario is tested by `KeyOrderingRule_Fix_IgnoredKeys_KeepTheirPlace`.

**KeyOrderingRule_Fix_AliasWouldComeBeforeItsAnchor_IsRefused**: The engine refuses a sort that puts an alias before its
anchor. This scenario is tested by `KeyOrderingRule_Fix_AliasWouldComeBeforeItsAnchor_IsRefused`.

**KeyOrderingRule_Fix_SyntaxError_LeavesTheTextUnchanged**: A document with a syntax error is not changed. This scenario
is tested by `KeyOrderingRule_Fix_SyntaxError_LeavesTheTextUnchanged`.

**KeyOrderingRule_Analyze_TwoFindingsInOneMapping_ShareTheEditsThatSortIt**: The findings of one mapping carry the same
edits, which give the sorted text. This scenario is tested by
`KeyOrderingRule_Analyze_TwoFindingsInOneMapping_ShareTheEditsThatSortIt`.

**KeyOrderingRule_Analyze_Contract_PartialFixabilityUnsafeLayoutPhaseAndKeyOrderRelaxation**: The rule is partially
fixable, with unsafe fixes, in the layout phase, with the relaxation of the key order, and null arguments are rejected.
This scenario is tested by `KeyOrderingRule_Analyze_Contract_PartialFixabilityUnsafeLayoutPhaseAndKeyOrderRelaxation`.
