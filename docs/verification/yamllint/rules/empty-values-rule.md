### EmptyValuesRule

#### Verification Approach

`EmptyValuesRule` is verified with unit tests in `EmptyValuesRuleTests.cs`. The rule depends on `SourceDocument` (with
its token view) and `OptionReader`, which are real in the tests, so no mocking is used. The tests build documents with
the `Yaml` helper where line endings and a missing final line feed matter, create the rule through its descriptor, and
assert on the findings and, for `Analyze`, on the edits. The expected findings are the output of yamllint 1.38 for the
same texts, which was compared with the tool on those texts, on generated variants, and on the YAML files of the
repository, with the default options and with each option switched off. Directive comments are applied by the linting
engine and are verified in its tests.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- The fix writes `null` after the indicator of each forbidden empty value, which is the value under YAML 1.1 and YAML
  1.2 already, keeps comments and line endings, and leaves
  the key of `{key:}` as a problem that is not fixable.
- A colon of a block mapping, a colon of a flow mapping (also before the closing brace), and a hyphen of a block
  sequence with nothing after it are reported with their messages at the column just after the indicator.
- A value that has a scalar, an explicit null, an anchor, a tag, an indented block, or an indentless sequence is not
  reported, and neither is a colon or hyphen inside a scalar; a comment after the indicator does not count as content.
- Each option switches off its own kind only.
- Line feed and carriage return line feed endings, a missing final line break, astral characters, several documents, an
  empty text, and a syntax error give the expected findings, and a `null` document is rejected.
- Each option accepts only a boolean, and every invalid or unknown option is reported together.
- Each finding has the empty span just after its indicator and the text ` null`, and applying all edits leaves no
  finding and keeps comments.

#### Test Scenarios

**EmptyValuesRule_Check_BlockMappingValue_ReportsAfterColon**: A key followed by another key, by the end of a nested
mapping, and by the end of the document is reported after its colon. This scenario is tested by
`EmptyValuesRule_Check_BlockMappingValue_ReportsAfterColon`.

**EmptyValuesRule_Check_ValueWithContent_ReportsNothing**: Values with an explicit null, an anchor, a tag, text, an
indented block, an indentless sequence, or a block scalar are not reported. This scenario is tested by
`EmptyValuesRule_Check_ValueWithContent_ReportsNothing`.

**EmptyValuesRule_Check_BlockSequenceEntry_ReportsAfterHyphen**: A hyphen followed by another hyphen, by a key, and by
the end of a sequence or the document is reported after the hyphen. This scenario is tested by
`EmptyValuesRule_Check_BlockSequenceEntry_ReportsAfterHyphen`.

**EmptyValuesRule_Check_FlowMappingValue_ReportsAfterColon**: A flow mapping value followed by a comma, by spaces and
the closing brace, or directly by the closing brace is reported after the colon. This scenario is tested by
`EmptyValuesRule_Check_FlowMappingValue_ReportsAfterColon`.

**EmptyValuesRule_Check_NestedFlowCollections_ChecksEveryMapping**: A pair in a flow sequence that a comma follows and a
nested mapping are reported, and a pair at the end of a sequence is not. This scenario is tested by
`EmptyValuesRule_Check_NestedFlowCollections_ChecksEveryMapping`.

**EmptyValuesRule_Check_ExplicitKeys_AreChecked**: Explicit values with no content are reported and explicit keys
without a value are not. This scenario is tested by `EmptyValuesRule_Check_ExplicitKeys_AreChecked`.

**EmptyValuesRule_Check_Options_SwitchOffEachCheck**: Each option removes the findings of its own kind only, and with
all off nothing is reported. This scenario is tested by `EmptyValuesRule_Check_Options_SwitchOffEachCheck`.

**EmptyValuesRule_Check_Comments_AreNotContent**: An empty value followed by a comment is reported, and a key whose
block follows a comment is not. This scenario is tested by `EmptyValuesRule_Check_Comments_AreNotContent`.

**EmptyValuesRule_Check_IndicatorsInScalars_ReportNothing**: Colons and hyphens inside scalars and block scalars are not
indicators. This scenario is tested by `EmptyValuesRule_Check_IndicatorsInScalars_ReportNothing`.

**EmptyValuesRule_Check_CrlfAndLf_GiveSameFindings**: Carriage return line feed endings give the same findings as line
feed endings. This scenario is tested by `EmptyValuesRule_Check_CrlfAndLf_GiveSameFindings`.

**EmptyValuesRule_Check_NoFinalLineBreak_ReportsLikeWithOne**: A text without a final line break is checked like one
with it. This scenario is tested by `EmptyValuesRule_Check_NoFinalLineBreak_ReportsLikeWithOne`.

**EmptyValuesRule_Check_AstralCharacterBefore_ReportsCodePointColumn**: The columns count code points. This scenario is
tested by `EmptyValuesRule_Check_AstralCharacterBefore_ReportsCodePointColumn`.

**EmptyValuesRule_Check_SeveralDocuments_ChecksEachOne**: Every document of a stream is checked. This scenario is tested
by `EmptyValuesRule_Check_SeveralDocuments_ChecksEachOne`.

**EmptyValuesRule_Check_NoContent_ReportsNothing**: An empty text, a blank line, a comment, and bare markers give no
finding. This scenario is tested by `EmptyValuesRule_Check_NoContent_ReportsNothing`.

**EmptyValuesRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError**: A syntax error does not stop the rule from
checking the text before the error. This scenario is tested by
`EmptyValuesRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError`.

**EmptyValuesRule_Check_FailureBeforeContent_ReportsNothing**: A failure before any token was settled leaves nothing to
check and does not throw. This scenario is tested by `EmptyValuesRule_Check_FailureBeforeContent_ReportsNothing`.

**EmptyValuesRule_Create_NoOptions_CreatesRuleWithId**: The option defaults are accepted and the rule has its
identifier. This scenario is tested by `EmptyValuesRule_Create_NoOptions_CreatesRuleWithId`.

**EmptyValuesRule_Check_NoOptions_ForbidsAllThreeKinds**: By default all three kinds are reported. This scenario is
tested by `EmptyValuesRule_Check_NoOptions_ForbidsAllThreeKinds`.

**EmptyValuesRule_Create_OptionOfWrongKind_ReportsOptionProblem**: A number, text, a quoted boolean, and a list for each
of the three options are reported with the option name, and no rule is created. This scenario is tested by
`EmptyValuesRule_Create_OptionOfWrongKind_ReportsOptionProblem`.

**EmptyValuesRule_Create_UnknownAndInvalidOptions_AreReportedTogether**: An unknown option is reported together with an
invalid one. This scenario is tested by `EmptyValuesRule_Create_UnknownAndInvalidOptions_AreReportedTogether`.

**EmptyValuesRule_Check_NullDocument_ThrowsArgumentNullException**: A null document is rejected when the rule is called,
by `Check` and by `Analyze`. This scenario is tested by
`EmptyValuesRule_Check_NullDocument_ThrowsArgumentNullException`.

**EmptyValuesRule_Analyze_Finding_InsertsNullAfterIndicator**: Each finding carries an empty span just after the colon
or hyphen and the text ` null`, with spaces and comments after the indicator, in flow mappings, and for the form
`{key:}`. This scenario is tested by `EmptyValuesRule_Analyze_Finding_InsertsNullAfterIndicator`.

**EmptyValuesRule_Analyze_ApplyingEdits_LeavesNoFinding**: The findings of `Analyze` are those of `Check`, and applying
all edits leaves a text without a finding and keeps the comment. This scenario is tested by
`EmptyValuesRule_Analyze_ApplyingEdits_LeavesNoFinding`.

**EmptyValuesRule_Fix_EmptyValues_BecomeExplicitNulls**: Empty values in block and flow mappings and in block sequences
get a space and `null` after the colon or hyphen, with comments, line endings, and several documents kept. This scenario
is tested by `EmptyValuesRule_Fix_EmptyValues_BecomeExplicitNulls`.

**EmptyValuesRule_Fix_Options_AreHonored**: Only the places that the options forbid are filled. This scenario is tested
by `EmptyValuesRule_Fix_Options_AreHonored`.

**EmptyValuesRule_Fix_ColonAtTheEndOfAFlowMapping_StaysAsAProblem**: The empty value of `{key:}` has no fix and stays
reported. This scenario is tested by `EmptyValuesRule_Fix_ColonAtTheEndOfAFlowMapping_StaysAsAProblem`.

**EmptyValuesRule_Analyze_Finding_HasTheInsertionOfTheNullAsItsEdit**: A finding has one insertion just after the
indicator. This scenario is tested by `EmptyValuesRule_Analyze_Finding_HasTheInsertionOfTheNullAsItsEdit`.

**EmptyValuesRule_Analyze_Contract_PartialFixabilityContentPhaseAndNoRelaxation**: The rule is partially fixable, in the
content phase, without a relaxation, and null arguments are rejected. This scenario is tested by
`EmptyValuesRule_Analyze_Contract_PartialFixabilityContentPhaseAndNoRelaxation`.
