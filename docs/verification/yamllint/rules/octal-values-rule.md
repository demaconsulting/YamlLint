### OctalValuesRule

#### Verification Approach

`OctalValuesRule` is verified with unit tests in `OctalValuesRuleTests.cs`. The rule depends on `SourceDocument` (with
its token view), `PlainScalarScanner`, and `OptionReader`, which are real in the tests, so no mocking is used. The tests
build documents with the `Yaml` helper where line endings and a missing final line feed matter, create the rule through
its descriptor, and assert on the findings and, for `Analyze`, on the edits. The expected findings are the output of
yamllint 1.38 for the same texts, which was compared with the tool on those texts, on generated variants, and on the
YAML files of the repository, with the default options and with each form switched off. Directive comments are applied
by the linting engine and are verified in its tests.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- The fix writes each reported number with the value that YAML 1.1 loads for it, only for the forbidden forms, and
  leaves a number of a YAML 1.2 document as a problem that is not fixable. The fix is unsafe: it is applied only with
  the unsafe fixes, because the YAML 1.2 reading of the data changes.
- A zero followed by octal digits and `0o` followed by octal digits are reported with their messages at the column just
  after the number; numbers with a sign, an underscore, the digit 8 or 9, or other text are not.
- Quoted, block, and tagged scalars, comments, and plain scalars of several lines are not reported; a scalar after an
  anchor is.
- Keys, values, and flow entries are checked, and each option switches off its own form only.
- Line feed and carriage return line feed endings, a missing final line break, astral characters, several documents, an
  empty text, and a syntax error give the expected findings, and a `null` document is rejected.
- Each option accepts only a boolean, and every invalid or unknown option is reported together.
- Each finding has the exact span of its scalar and the replacement of a fix: the decimal value of an implicit octal
  number and the quoted text for an explicit one, with the values of YAML 1.2 in a document declared as such, and
  applying all edits leaves no finding.

#### Test Scenarios

**OctalValuesRule_Check_ImplicitOctal_ReportsAtEndOfNumber**: Zero followed by octal digits is reported at the column
just after the number. This scenario is tested by `OctalValuesRule_Check_ImplicitOctal_ReportsAtEndOfNumber`.

**OctalValuesRule_Check_ExplicitOctal_ReportsAtEndOfNumber**: `0o` followed by octal digits is reported at the column
just after the number. This scenario is tested by `OctalValuesRule_Check_ExplicitOctal_ReportsAtEndOfNumber`.

**OctalValuesRule_Check_OtherNumbers_ReportsNothing**: Numbers with a sign, an underscore, the digit 8 or 9, a capital
O, other prefixes, or other text, and the number 0, are not reported. This scenario is tested by
`OctalValuesRule_Check_OtherNumbers_ReportsNothing`.

**OctalValuesRule_Check_QuotedAndBlockScalars_ReportsNothing**: Quoted numbers and numbers in block scalars are not
reported. This scenario is tested by `OctalValuesRule_Check_QuotedAndBlockScalars_ReportsNothing`.

**OctalValuesRule_Check_ScalarAfterTag_ReportsNothingButAfterAnchorIsChecked**: Tagged numbers are not reported and an
anchored number is. This scenario is tested by
`OctalValuesRule_Check_ScalarAfterTag_ReportsNothingButAfterAnchorIsChecked`.

**OctalValuesRule_Check_KeysValuesAndFlowEntries_ReportsEach**: Numbers as keys and values and in flow sequences and
mappings are reported. This scenario is tested by `OctalValuesRule_Check_KeysValuesAndFlowEntries_ReportsEach`.

**OctalValuesRule_Check_KeyBeforeClosingBracket_ReportsEndOfNumberWithoutColon**: A number as a key whose colon stands
directly before the closing brace or bracket is reported at the column just after the number, before the colon. This
scenario is tested by `OctalValuesRule_Check_KeyBeforeClosingBracket_ReportsEndOfNumberWithoutColon`.

**OctalValuesRule_Check_Options_SwitchOffEachCheck**: Each option removes the findings of its own form only, and with
both off nothing is reported. This scenario is tested by `OctalValuesRule_Check_Options_SwitchOffEachCheck`.

**OctalValuesRule_Check_Comments_AreNotChecked**: Numbers in comments are not reported, and a number with a comment
after it is. This scenario is tested by `OctalValuesRule_Check_Comments_AreNotChecked`.

**OctalValuesRule_Check_MultiLinePlainScalar_ReportsNothing**: A plain scalar that folds two numbers into one value is
not reported. This scenario is tested by `OctalValuesRule_Check_MultiLinePlainScalar_ReportsNothing`.

**OctalValuesRule_Check_CrlfAndLf_GiveSameFindings**: Carriage return line feed endings give the same findings as line
feed endings. This scenario is tested by `OctalValuesRule_Check_CrlfAndLf_GiveSameFindings`.

**OctalValuesRule_Check_NoFinalLineBreak_ReportsLikeWithOne**: A text without a final line break is checked like one
with it. This scenario is tested by `OctalValuesRule_Check_NoFinalLineBreak_ReportsLikeWithOne`.

**OctalValuesRule_Check_AstralCharacterBefore_ReportsCodePointColumn**: The columns count code points. This scenario is
tested by `OctalValuesRule_Check_AstralCharacterBefore_ReportsCodePointColumn`.

**OctalValuesRule_Check_SeveralDocuments_ChecksEachOne**: Every document of a stream is checked. This scenario is tested
by `OctalValuesRule_Check_SeveralDocuments_ChecksEachOne`.

**OctalValuesRule_Check_NoContent_ReportsNothing**: An empty text, a blank line, a comment, and a bare marker give no
finding. This scenario is tested by `OctalValuesRule_Check_NoContent_ReportsNothing`.

**OctalValuesRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError**: A syntax error does not stop the rule from
checking the text before the error. This scenario is tested by
`OctalValuesRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError`.

**OctalValuesRule_Check_FailureBeforeContent_ReportsNothing**: A failure before any token was settled leaves nothing to
check and does not throw. This scenario is tested by `OctalValuesRule_Check_FailureBeforeContent_ReportsNothing`.

**OctalValuesRule_Create_NoOptions_CreatesRuleWithId**: The option defaults are accepted and the rule has its
identifier. This scenario is tested by `OctalValuesRule_Create_NoOptions_CreatesRuleWithId`.

**OctalValuesRule_Check_NoOptions_ForbidsBothForms**: By default both forms are reported. This scenario is tested by
`OctalValuesRule_Check_NoOptions_ForbidsBothForms`.

**OctalValuesRule_Create_OptionOfWrongKind_ReportsOptionProblem**: A number, text, a quoted boolean, and a list for each
option are reported with the option name, and no rule is created. This scenario is tested by
`OctalValuesRule_Create_OptionOfWrongKind_ReportsOptionProblem`.

**OctalValuesRule_Create_UnknownAndInvalidOptions_AreReportedTogether**: An unknown option is reported together with an
invalid one. This scenario is tested by `OctalValuesRule_Create_UnknownAndInvalidOptions_AreReportedTogether`.

**OctalValuesRule_Check_NullDocument_ThrowsArgumentNullException**: A null document is rejected when the rule is called,
by `Check` and by `Analyze`. This scenario is tested by
`OctalValuesRule_Check_NullDocument_ThrowsArgumentNullException`.

**OctalValuesRule_Analyze_Finding_HasSpanAndReplacement**: Each finding carries the half-open span of the scalar and the
decimal value, or the quoted text for an explicit number, including a number that does not fit a 64-bit integer. This
scenario is tested by `OctalValuesRule_Analyze_Finding_HasSpanAndReplacement`.

**OctalValuesRule_Analyze_Yaml12Document_ReplacesWithYaml12Value**: In a document declared as YAML 1.2 the replacement
is the number without leading zeros, or the decimal value of the explicit number. This scenario is tested by
`OctalValuesRule_Analyze_Yaml12Document_ReplacesWithYaml12Value`.

**OctalValuesRule_Analyze_ApplyingEdits_LeavesNoFinding**: The findings of `Analyze` are those of `Check`, and applying
all edits leaves a text without a finding. This scenario is tested by
`OctalValuesRule_Analyze_ApplyingEdits_LeavesNoFinding`.

**OctalValuesRule_Fix_Numbers_AreWrittenWithTheirValue**: Implicit octal numbers become their decimal value and explicit
ones the quoted text that YAML 1.1 reads, in values, keys, and flow collections, with the data and everything else kept.
This scenario is tested by `OctalValuesRule_Fix_Numbers_AreWrittenWithTheirValue`.

**OctalValuesRule_Fix_Options_AreHonored**: Only the forbidden form is fixed. This scenario is tested by
`OctalValuesRule_Fix_Options_AreHonored`.

**OctalValuesRule_Fix_Yaml12Document_StaysAsAProblem**: A number in a document that declares YAML 1.2 has no fix and
stays reported. This scenario is tested by `OctalValuesRule_Fix_Yaml12Document_StaysAsAProblem`.

**OctalValuesRule_Analyze_Finding_HasTheReplacementOfTheScalarAsItsEdit**: A finding has one edit that replaces the
scalar. This scenario is tested by `OctalValuesRule_Analyze_Finding_HasTheReplacementOfTheScalarAsItsEdit`.

**OctalValuesRule_Analyze_Contract_PartialFixabilityUnsafeContentPhaseAndYaml12ValuesRelaxation**: The rule is partially
fixable, with unsafe fixes, in the content phase, with the YAML 1.2 values relaxation, and null arguments are rejected.
This scenario is tested by
`OctalValuesRule_Analyze_Contract_PartialFixabilityUnsafeContentPhaseAndYaml12ValuesRelaxation`.
