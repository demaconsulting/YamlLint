### TruthyRule

#### Verification Approach

`TruthyRule` is verified with unit tests in `TruthyRuleTests.cs`. The rule depends on `SourceDocument` (with its token
view), `PlainScalarScanner`, and `OptionReader`, which are real in the tests, so no mocking is used. The tests build
documents with the `Yaml` helper where line endings and a missing final line feed matter, create the rule through its
descriptor, and assert on the findings and, for `Analyze`, on the edits. The expected findings are the output of
yamllint 1.38 for the same texts, which was compared with the tool on those texts, on generated variants, and on the
YAML files of the repository, with the default options and with other allowed words and with the keys not checked.
Directive comments are applied by the linting engine and are verified in its tests.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- The fix replaces each reported word with the canonical boolean that keeps its meaning, the first allowed word or the
  tagged boolean as the options say, and keeps the data under YAML 1.1, the comments, and the line endings. The fix is
  unsafe: it is applied only with the unsafe fixes, because the YAML 1.2 reading of the data changes.
- Each of the 18 words is reported at its first character unless it is allowed; `true` and `false` are allowed by
  default; other text is not reported.
- The message lists the allowed words in ordinal order.
- Quoted, block, and tagged scalars and comments are not checked; a scalar after an anchor is.
- Keys and values are checked, and `check-keys: false` skips keys only.
- `allowed-values` sets the accepted words, including none and all.
- In a document declared as YAML 1.2 only the spellings of `true` and `false` are checked, and the declaration ends at a
  document end marker.
- Line feed and carriage return line feed endings, a missing final line break, astral characters, several documents, an
  empty text, and a syntax error give the expected findings, and a `null` document is rejected.
- Each option accepts only a value of its kind, and every invalid or unknown option is reported together.
- Each finding has the exact span of its scalar and the replacement of a fix: the first allowed word with the same
  meaning or the tagged boolean, and applying all edits leaves no finding.

#### Test Scenarios

**TruthyRule_Check_TruthyWords_ReportsEachNotAllowed**: Each of the 16 words other than `true` and `false` is reported
by default at its first character. This scenario is tested by `TruthyRule_Check_TruthyWords_ReportsEachNotAllowed`.

**TruthyRule_Check_AllowedAndOtherWords_ReportsNothing**: `true`, `false`, and text that is not one of the words are not
reported. This scenario is tested by `TruthyRule_Check_AllowedAndOtherWords_ReportsNothing`.

**TruthyRule_Check_Message_ListsAllowedWordsInOrdinalOrder**: The message lists the allowed words sorted by ordinal
comparison, a capital before lower case. This scenario is tested by
`TruthyRule_Check_Message_ListsAllowedWordsInOrdinalOrder`.

**TruthyRule_Check_QuotedAndBlockScalars_ReportsNothing**: Quoted words and words in block scalars are not reported.
This scenario is tested by `TruthyRule_Check_QuotedAndBlockScalars_ReportsNothing`.

**TruthyRule_Check_ScalarAfterTag_ReportsNothingButAfterAnchorIsChecked**: Tagged words are not reported and an anchored
word is. This scenario is tested by `TruthyRule_Check_ScalarAfterTag_ReportsNothingButAfterAnchorIsChecked`.

**TruthyRule_Check_KeysAndValues_ReportsBoth**: Words as keys and values of block and flow mappings, in explicit keys,
and in a flow sequence are reported in document order. This scenario is tested by
`TruthyRule_Check_KeysAndValues_ReportsBoth`.

**TruthyRule_Check_KeyBeforeClosingBracket_IsChecked**: A word as a key whose colon stands directly before the closing
brace or bracket is reported at its first character. This scenario is tested by
`TruthyRule_Check_KeyBeforeClosingBracket_IsChecked`.

**TruthyRule_Check_CheckKeysFalse_SkipsKeysOnly**: With `check-keys` false the keys, including explicit keys, are not
reported and the values are. This scenario is tested by `TruthyRule_Check_CheckKeysFalse_SkipsKeysOnly`.

**TruthyRule_Check_AllowedValues_SetsTheAcceptedWords**: With `yes` and `no` allowed, those and text pass, and `true`,
`false`, `on`, and `off` are reported with the allowed words in the message. This scenario is tested by
`TruthyRule_Check_AllowedValues_SetsTheAcceptedWords`.

**TruthyRule_Check_EmptyAllowedValues_ReportsEveryWord**: An empty list reports `true` and `false` with an empty list in
the message. This scenario is tested by `TruthyRule_Check_EmptyAllowedValues_ReportsEveryWord`.

**TruthyRule_Check_AllWordsAllowed_ReportsNothing**: With all 18 words allowed nothing is reported. This scenario is
tested by `TruthyRule_Check_AllWordsAllowed_ReportsNothing`.

**TruthyRule_Check_Yaml12Directive_ChecksOnlyTrueAndFalse**: After `%YAML 1.2`, `yes` and `on` are not reported and the
spelling `True` is. This scenario is tested by `TruthyRule_Check_Yaml12Directive_ChecksOnlyTrueAndFalse`.

**TruthyRule_Check_OtherDirective_ChecksAllWords**: `%YAML 1.1` and a tag directive leave all 18 words checked. This
scenario is tested by `TruthyRule_Check_OtherDirective_ChecksAllWords`.

**TruthyRule_Check_Yaml12Directive_EndsAtDocumentEndMarker**: The declaration holds for a second document of the stream
and ends at the end marker. This scenario is tested by `TruthyRule_Check_Yaml12Directive_EndsAtDocumentEndMarker`.

**TruthyRule_Check_Comments_AreNotChecked**: Words in comments and in a glued `x#yes` are not reported, and a word with
a comment after it is. This scenario is tested by `TruthyRule_Check_Comments_AreNotChecked`.

**TruthyRule_Check_MultiLinePlainScalar_ReportsNothing**: A plain scalar that folds `yes` and `no` into one value is not
reported. This scenario is tested by `TruthyRule_Check_MultiLinePlainScalar_ReportsNothing`.

**TruthyRule_Check_CrlfAndLf_GiveSameFindings**: Carriage return line feed endings give the same findings as line feed
endings. This scenario is tested by `TruthyRule_Check_CrlfAndLf_GiveSameFindings`.

**TruthyRule_Check_NoFinalLineBreak_ReportsLikeWithOne**: A text without a final line break is checked like one with it.
This scenario is tested by `TruthyRule_Check_NoFinalLineBreak_ReportsLikeWithOne`.

**TruthyRule_Check_AstralCharacterBefore_ReportsCodePointColumn**: The columns count code points, so that characters
outside the Basic Multilingual Plane do not shift a finding. This scenario is tested by
`TruthyRule_Check_AstralCharacterBefore_ReportsCodePointColumn`.

**TruthyRule_Check_SeveralDocuments_ChecksEachOne**: Every document of a stream is checked. This scenario is tested by
`TruthyRule_Check_SeveralDocuments_ChecksEachOne`.

**TruthyRule_Check_NoContent_ReportsNothing**: An empty text, a blank line, a comment, and a bare marker give no
finding. This scenario is tested by `TruthyRule_Check_NoContent_ReportsNothing`.

**TruthyRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError**: A syntax error does not stop the rule from checking
the text before the error. This scenario is tested by `TruthyRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError`.

**TruthyRule_Check_FailureBeforeContent_ReportsNothing**: A failure before any token was settled leaves nothing to check
and does not throw. This scenario is tested by `TruthyRule_Check_FailureBeforeContent_ReportsNothing`.

**TruthyRule_Create_NoOptions_CreatesRuleWithId**: The option defaults are accepted and the rule has its identifier.
This scenario is tested by `TruthyRule_Create_NoOptions_CreatesRuleWithId`.

**TruthyRule_Check_NoOptions_UsesDefaults**: By default `true` and `false` are accepted as keys and values, and another
word as a key is reported. This scenario is tested by `TruthyRule_Check_NoOptions_UsesDefaults`.

**TruthyRule_Create_AllowedValuesInvalid_ReportsOptionProblem**: A boolean, a number, a text, a list with an unknown
word, a word in the wrong case, a word with a space, and an abbreviation are each reported with the option name and the
18 words, and no rule is created. This scenario is tested by
`TruthyRule_Create_AllowedValuesInvalid_ReportsOptionProblem`.

**TruthyRule_Create_AllowedValuesValid_CreatesRule**: The empty list, the list of all 18 words, and a list with a
repeated word are accepted. This scenario is tested by `TruthyRule_Create_AllowedValuesValid_CreatesRule`.

**TruthyRule_Create_CheckKeysOfWrongKind_ReportsOptionProblem**: A number, text, a quoted boolean, and a list for
`check-keys` are reported with the option name. This scenario is tested by
`TruthyRule_Create_CheckKeysOfWrongKind_ReportsOptionProblem`.

**TruthyRule_Create_UnknownAndInvalidOptions_AreReportedTogether**: An unknown option is reported together with an
invalid one. This scenario is tested by `TruthyRule_Create_UnknownAndInvalidOptions_AreReportedTogether`.

**TruthyRule_Check_NullDocument_ThrowsArgumentNullException**: A null document is rejected when the rule is called, by
`Check` and by `Analyze`, not when the findings are read. This scenario is tested by
`TruthyRule_Check_NullDocument_ThrowsArgumentNullException`.

**TruthyRule_Analyze_Finding_HasSpanAndReplacement**: Each finding carries the half-open span of the scalar and the
replacement `true` or `false`. This scenario is tested by `TruthyRule_Analyze_Finding_HasSpanAndReplacement`.

**TruthyRule_Analyze_Replacement_IsFirstAllowedWordOfSameMeaning**: The replacement is the first allowed word with the
same meaning, or the tagged boolean when none is allowed. This scenario is tested by
`TruthyRule_Analyze_Replacement_IsFirstAllowedWordOfSameMeaning`.

**TruthyRule_Analyze_Yaml12Document_ReplacesOnlyWithTrueFalseSpellings**: In a document declared as YAML 1.2 only the
spellings of true and false are candidates. This scenario is tested by
`TruthyRule_Analyze_Yaml12Document_ReplacesOnlyWithTrueFalseSpellings`.

**TruthyRule_Analyze_ApplyingEdits_LeavesNoFinding**: The findings of `Analyze` are those of `Check`, and applying all
edits leaves a text without a finding, for several lists of allowed words. This scenario is tested by
`TruthyRule_Analyze_ApplyingEdits_LeavesNoFinding`.

**TruthyRule_Fix_Words_AreReplacedByCanonicalBooleans**: Plain words in values, keys, flow collections, and several
documents become `true` or `false` with comments, line endings, and the data kept; quoted, tagged, and block scalars and
comments are left. This scenario is tested by `TruthyRule_Fix_Words_AreReplacedByCanonicalBooleans`.

**TruthyRule_Fix_Options_AreHonored**: The replacement is the first allowed word with the same meaning, the keys stay
when `check-keys` is false, and the tagged boolean is written when no word is allowed. This scenario is tested by
`TruthyRule_Fix_Options_AreHonored`.

**TruthyRule_Analyze_Finding_HasTheReplacementOfTheScalarAsItsEdit**: A finding has one edit that replaces the scalar.
This scenario is tested by `TruthyRule_Analyze_Finding_HasTheReplacementOfTheScalarAsItsEdit`.

**TruthyRule_Analyze_Contract_FullFixabilityUnsafeContentPhaseAndYaml12ValuesRelaxation**: The rule is fully fixable,
with unsafe fixes, in the content phase, with the YAML 1.2 values relaxation, and null arguments are rejected. This
scenario is tested by `TruthyRule_Analyze_Contract_FullFixabilityUnsafeContentPhaseAndYaml12ValuesRelaxation`.
