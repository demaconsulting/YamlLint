### FloatValuesRule

#### Verification Approach

`FloatValuesRule` is verified with unit tests in `FloatValuesRuleTests.cs`. The rule depends on `SourceDocument` (with
its token view), `PlainScalarScanner`, and `OptionReader`, which are real in the tests, so no mocking is used. The tests
build documents with the `Yaml` helper where line endings and a missing final line feed matter, create the rule through
its descriptor, and assert on the findings and, for `Analyze`, on the edits. The expected findings are the output of
yamllint 1.38 for the same texts, which was compared with the tool on those texts, on generated variants, and on the
YAML files of the repository, with each option on alone and with all four on. Directive comments are applied by the
linting engine and are verified in its tests.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- The fix writes a decimal with a leading zero and a number without an exponent only where YAML 1.1 loads the same
  value, and leaves the other numbers, the not-a-number values, and the infinite values as problems that are not
  fixable. The fix is unsafe: it is applied only with the unsafe fixes.
- Each of the four options reports its own form, with its message, at the first character of the number, and only when
  it is on; with every option at its default nothing is reported.
- The spellings that each option accepts and rejects follow yamllint: the three spellings of the not-a-number value
  without a sign, and the three spellings of the infinite value with an optional sign.
- A number that breaks two options is reported once for each, the exponent first.
- Quoted, block, and tagged scalars, comments, and plain scalars of several lines are not reported; a scalar after an
  anchor is.
- Keys, values, and flow entries are checked.
- Line feed and carriage return line feed endings, a missing final line break, astral characters, several documents, an
  empty text, and a syntax error give the expected findings, and a `null` document is rejected.
- Each option accepts only a boolean, and every invalid or unknown option is reported together.
- Each finding of a decimal or a number with an exponent has the exact span of its scalar and one replacement that
  applies the enabled options, a number that cannot be fixed has no edit, and applying all edits leaves no finding.

#### Test Scenarios

**FloatValuesRule_Check_MissingNumeral_ReportsAtStartOfNumber**: A decimal that starts with the point, with or without a
sign or an exponent, is reported when the option is on. This scenario is tested by
`FloatValuesRule_Check_MissingNumeral_ReportsAtStartOfNumber`.

**FloatValuesRule_Check_NumeralPresent_ReportsNothing**: Decimals with a digit before the point and malformed numbers
are not reported by the option. This scenario is tested by `FloatValuesRule_Check_NumeralPresent_ReportsNothing`.

**FloatValuesRule_Check_ScientificNotation_ReportsAtStartOfNumber**: Numbers with an exponent, of every accepted shape,
are reported when the option is on. This scenario is tested by
`FloatValuesRule_Check_ScientificNotation_ReportsAtStartOfNumber`.

**FloatValuesRule_Check_NoExponent_ReportsNothing**: Numbers without a complete exponent, with an underscore, or with
other prefixes are not reported by the option. This scenario is tested by
`FloatValuesRule_Check_NoExponent_ReportsNothing`.

**FloatValuesRule_Check_NotANumber_ReportsOnlyTheThreeSpellings**: `.nan`, `.NaN`, and `.NAN` are reported when the
option is on, and other spellings, a sign, and a longer text are not. This scenario is tested by
`FloatValuesRule_Check_NotANumber_ReportsOnlyTheThreeSpellings`.

**FloatValuesRule_Check_Infinite_ReportsOnlyTheSpellings**: `.inf`, `.Inf`, and `.INF`, with an optional sign, are
reported when the option is on, and other spellings and a longer text are not. This scenario is tested by
`FloatValuesRule_Check_Infinite_ReportsOnlyTheSpellings`.

**FloatValuesRule_Check_NoOptions_ReportsNothing**: With the options at their defaults nothing is reported for any form.
This scenario is tested by `FloatValuesRule_Check_NoOptions_ReportsNothing`.

**FloatValuesRule_Check_Options_ReportEachOwnForms**: Each option alone reports its own line of a document that has one
of each form, and all four together report all lines. This scenario is tested by
`FloatValuesRule_Check_Options_ReportEachOwnForms`.

**FloatValuesRule_Check_NumberBreakingTwoOptions_ReportsBothInOrder**: A decimal that starts with the point and has an
exponent is reported for the exponent first and then for the missing digit. This scenario is tested by
`FloatValuesRule_Check_NumberBreakingTwoOptions_ReportsBothInOrder`.

**FloatValuesRule_Check_QuotedAndBlockScalars_ReportsNothing**: Quoted numbers and numbers in block scalars are not
reported. This scenario is tested by `FloatValuesRule_Check_QuotedAndBlockScalars_ReportsNothing`.

**FloatValuesRule_Check_ScalarAfterTag_ReportsNothingButAfterAnchorIsChecked**: Tagged numbers are not reported and an
anchored value is. This scenario is tested by
`FloatValuesRule_Check_ScalarAfterTag_ReportsNothingButAfterAnchorIsChecked`.

**FloatValuesRule_Check_KeysValuesAndFlowEntries_ReportsEach**: Numbers as keys and values and in flow sequences and
mappings are reported. This scenario is tested by `FloatValuesRule_Check_KeysValuesAndFlowEntries_ReportsEach`.

**FloatValuesRule_Check_KeyBeforeClosingBracket_IsChecked**: A number as a key whose colon stands directly before the
closing brace or bracket is reported at its first character. This scenario is tested by
`FloatValuesRule_Check_KeyBeforeClosingBracket_IsChecked`.

**FloatValuesRule_Check_Comments_AreNotChecked**: Numbers in comments are not reported, and a number with a comment
after it is. This scenario is tested by `FloatValuesRule_Check_Comments_AreNotChecked`.

**FloatValuesRule_Check_MultiLinePlainScalar_ReportsNothing**: A plain scalar that folds numbers into one value is not
reported. This scenario is tested by `FloatValuesRule_Check_MultiLinePlainScalar_ReportsNothing`.

**FloatValuesRule_Check_CrlfAndLf_GiveSameFindings**: Carriage return line feed endings give the same findings as line
feed endings. This scenario is tested by `FloatValuesRule_Check_CrlfAndLf_GiveSameFindings`.

**FloatValuesRule_Check_NoFinalLineBreak_ReportsLikeWithOne**: A text without a final line break is checked like one
with it. This scenario is tested by `FloatValuesRule_Check_NoFinalLineBreak_ReportsLikeWithOne`.

**FloatValuesRule_Check_AstralCharacterBefore_ReportsCodePointColumn**: The columns count code points. This scenario is
tested by `FloatValuesRule_Check_AstralCharacterBefore_ReportsCodePointColumn`.

**FloatValuesRule_Check_SeveralDocuments_ChecksEachOne**: Every document of a stream is checked. This scenario is tested
by `FloatValuesRule_Check_SeveralDocuments_ChecksEachOne`.

**FloatValuesRule_Check_NoContent_ReportsNothing**: An empty text, a blank line, a comment, and a bare marker give no
finding. This scenario is tested by `FloatValuesRule_Check_NoContent_ReportsNothing`.

**FloatValuesRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError**: A syntax error does not stop the rule from
checking the text before the error. This scenario is tested by
`FloatValuesRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError`.

**FloatValuesRule_Check_FailureBeforeContent_ReportsNothing**: A failure before any token was settled leaves nothing to
check and does not throw. This scenario is tested by `FloatValuesRule_Check_FailureBeforeContent_ReportsNothing`.

**FloatValuesRule_Create_NoOptions_CreatesRuleWithId**: The option defaults are accepted and the rule has its
identifier. This scenario is tested by `FloatValuesRule_Create_NoOptions_CreatesRuleWithId`.

**FloatValuesRule_Create_OptionOfWrongKind_ReportsOptionProblem**: A number, text, a quoted boolean, and a list for each
of the four options are reported with the option name, and no rule is created. This scenario is tested by
`FloatValuesRule_Create_OptionOfWrongKind_ReportsOptionProblem`.

**FloatValuesRule_Create_UnknownAndInvalidOptions_AreReportedTogether**: An unknown option is reported together with an
invalid one. This scenario is tested by `FloatValuesRule_Create_UnknownAndInvalidOptions_AreReportedTogether`.

**FloatValuesRule_Check_NullDocument_ThrowsArgumentNullException**: A null document is rejected when the rule is called,
by `Check` and by `Analyze`. This scenario is tested by
`FloatValuesRule_Check_NullDocument_ThrowsArgumentNullException`.

**FloatValuesRule_Analyze_Finding_HasSpanAndReplacement**: Each finding of a number carries the half-open span of the
scalar and one replacement for both options: a zero before the point, or a plain decimal with the value of the exponent
applied, with the sign kept and one digit on each side of the point. This scenario is tested by
`FloatValuesRule_Analyze_Finding_HasSpanAndReplacement`.

**FloatValuesRule_Analyze_Replacement_AppliesOnlyEnabledOptions**: With only the numeral option on a decimal keeps its
exponent, and with only the exponent option on it is written out. This scenario is tested by
`FloatValuesRule_Analyze_Replacement_AppliesOnlyEnabledOptions`.

**FloatValuesRule_Analyze_NoCanonicalForm_HasNoEdit**: Exponents above 1000 or below -1000, one that does not fit an
integer, a value that is not a number, and an infinite value are reported without an edit. This scenario is tested by
`FloatValuesRule_Analyze_NoCanonicalForm_HasNoEdit`.

**FloatValuesRule_Analyze_ExponentAtTheLimit_IsWrittenOut**: The exponents 1000 and -1000 are written out in full. This
scenario is tested by `FloatValuesRule_Analyze_ExponentAtTheLimit_IsWrittenOut`.

**FloatValuesRule_Analyze_ApplyingEdits_LeavesNoFinding**: The findings of `Analyze` are those of `Check`, and applying
all edits, each once, leaves a text without a finding. This scenario is tested by
`FloatValuesRule_Analyze_ApplyingEdits_LeavesNoFinding`.

**FloatValuesRule_Fix_Numbers_AreWrittenWithTheirValue**: A decimal without a leading zero and a number with an exponent
are written out with the same value under YAML 1.1, with the data and everything else kept. This scenario is tested by
`FloatValuesRule_Fix_Numbers_AreWrittenWithTheirValue`.

**FloatValuesRule_Fix_NumberWithoutSafeSpelling_StaysAsAProblem**: Not-a-number and infinite values, and numbers that
YAML 1.1 reads as text, have no fix and stay reported as problems that are not fixable. This scenario is tested by
`FloatValuesRule_Fix_NumberWithoutSafeSpelling_StaysAsAProblem`.

**FloatValuesRule_Analyze_Findings_ShareOneEditOrHaveNone**: The two findings of one scalar share one edit, and a
finding without a safe spelling has none. This scenario is tested by
`FloatValuesRule_Analyze_Findings_ShareOneEditOrHaveNone`.

**FloatValuesRule_Analyze_Contract_PartialFixabilityUnsafeContentPhaseAndYaml12ValuesRelaxation**: The rule is partially
fixable, with unsafe fixes, in the content phase, with the YAML 1.2 values relaxation, and null arguments are rejected.
This scenario is tested by
`FloatValuesRule_Analyze_Contract_PartialFixabilityUnsafeContentPhaseAndYaml12ValuesRelaxation`.
