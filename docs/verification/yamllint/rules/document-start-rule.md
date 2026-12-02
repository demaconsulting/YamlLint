### DocumentStartRule

#### Verification Approach

`DocumentStartRule` is verified with unit tests in `DocumentStartRuleTests.cs`. The rule depends on
`SourceDocument` (with its token view) and `OptionReader`, which are real in the tests, so no mocking is used. The
tests build documents with the `Yaml` helper, which makes line endings and a missing final line feed explicit, create
the rule through its descriptor, and assert on the findings. The expected findings are the output of yamllint 1.38
for the same texts, which was compared with the tool on those texts and on generated variants of the YAML files of
the repository. Directive comments are applied by the linting engine and are verified in its tests.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- By default a document without the marker is reported once, as `missing document start "---"`, at column 1 of the
  line of its first token, whatever kind that token is, and not at a comment or blank line before it.
- A document with the marker, with or without a directive before it, and text without content give no finding.
- A document after a document end marker needs its own marker, and a document end marker after another one is
  reported.
- With `present` off, each marker is reported as `found forbidden document start "---"` at its position.
- The option accepts a boolean only, defaults to `true`, and every invalid or unknown option is reported together,
  naming the option.
- Line feed and carriage return line feed endings, a missing final line break, and astral characters do not change
  the findings.
- A syntax error does not stop the rule from checking the text before it, and a `null` document is rejected.
- The fix inserts a missing start marker on a line of its own in front of the first token with the terminator of the
  document, removes a forbidden marker, leaves a needed separator alone, and the rule states the fixability partial.

#### Test Scenarios

**DocumentStartRule_Check_NoOptions_RequiresMarkerAndReportsFirstContentLine**: A mapping without a marker is
reported at line 1, column 1 by default. This scenario is tested by
`DocumentStartRule_Check_NoOptions_RequiresMarkerAndReportsFirstContentLine`.

**DocumentStartRule_Check_MarkerPresent_ReportsNothing**: Nine documents that start with the marker, alone, with
content on its line, with a block scalar, a tag, an anchor, a sequence, a directive, or a comment before it, give no
finding. This scenario is tested by `DocumentStartRule_Check_MarkerPresent_ReportsNothing`.

**DocumentStartRule_Check_NoContent_ReportsNothing**: Empty text, blank lines, and comments give no finding, with
the marker required or forbidden. This scenario is tested by `DocumentStartRule_Check_NoContent_ReportsNothing`.

**DocumentStartRule_Check_CommentsAndBlankLinesFirst_ReportsLineOfFirstToken**: A comment and a blank line before
the content move the finding to the line of the content. This scenario is tested by
`DocumentStartRule_Check_CommentsAndBlankLinesFirst_ReportsLineOfFirstToken`.

**DocumentStartRule_Check_AnyFirstToken_ReportsMissingMarker**: Ten documents whose first token is a block mapping,
a flow sequence, a flow mapping, a block sequence, a quoted scalar, a block scalar value, an explicit key, a tag, or
an anchor are each reported at line 1, column 1. This scenario is tested by
`DocumentStartRule_Check_AnyFirstToken_ReportsMissingMarker`.

**DocumentStartRule_Check_DocumentAfterDocumentEnd_ReportsItsFirstLine**: A document after an end marker, directly
and after a comment and a blank line, is reported at its first content line. This scenario is tested by
`DocumentStartRule_Check_DocumentAfterDocumentEnd_ReportsItsFirstLine`.

**DocumentStartRule_Check_DocumentEndAfterDocumentEnd_IsReported**: A second end marker in a row is reported. This
scenario is tested by `DocumentStartRule_Check_DocumentEndAfterDocumentEnd_IsReported`.

**DocumentStartRule_Check_SeveralDocuments_ReportsOnlyThoseWithoutMarker**: Of several documents, only the one
without a marker is reported. This scenario is tested by
`DocumentStartRule_Check_SeveralDocuments_ReportsOnlyThoseWithoutMarker`.

**DocumentStartRule_Check_PresentFalse_ReportsEachMarker**: Nine texts with the marker forbidden report each marker,
including after a directive, and report nothing for text without a marker. This scenario is tested by
`DocumentStartRule_Check_PresentFalse_ReportsEachMarker`.

**DocumentStartRule_Check_PresentTrue_BehavesAsDefault**: Setting the option to `true` gives the same finding as
the default. This scenario is tested by `DocumentStartRule_Check_PresentTrue_BehavesAsDefault`.

**DocumentStartRule_Check_CrlfAndLf_GiveSameFindings**: Documents with and without markers give the same findings
with both line endings, with the marker required and forbidden. This scenario is tested by
`DocumentStartRule_Check_CrlfAndLf_GiveSameFindings`.

**DocumentStartRule_Check_NoFinalLineBreak_ReportsLikeWithOne**: A text without a final line feed gives the same
finding. This scenario is tested by `DocumentStartRule_Check_NoFinalLineBreak_ReportsLikeWithOne`.

**DocumentStartRule_Check_AstralCharacterInComment_ReportsLineOfContent**: A comment with an astral character
does not shift the line of the finding. This scenario is tested by
`DocumentStartRule_Check_AstralCharacterInComment_ReportsLineOfContent`.

**DocumentStartRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError**: A document without a marker whose last
line has an unclosed quote is reported at line 1. This scenario is tested by
`DocumentStartRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError`.

**DocumentStartRule_Check_FailureBeforeContent_ReportsNothing**: Texts on which the scanner fails before the first
token is settled give no finding and no exception. This scenario is tested by
`DocumentStartRule_Check_FailureBeforeContent_ReportsNothing`.

**DocumentStartRule_Create_NoOptions_CreatesRuleWithId**: No options create the rule with the identifier
`document-start` and without problems. This scenario is tested by
`DocumentStartRule_Create_NoOptions_CreatesRuleWithId`.

**DocumentStartRule_Create_PresentOfWrongKind_ReportsOptionProblem**: An integer, text, a quoted word, and a list
are rejected with the problem `option "present" must be true or false`. This scenario is tested by
`DocumentStartRule_Create_PresentOfWrongKind_ReportsOptionProblem`.

**DocumentStartRule_Create_UnknownAndInvalidOptions_AreReportedTogether**: An unknown option and an invalid value
are both reported, and the unknown one lists the allowed option. This scenario is tested by
`DocumentStartRule_Create_UnknownAndInvalidOptions_AreReportedTogether`.

**DocumentStartRule_Check_NullDocument_ThrowsArgumentNullException**: A `null` document is rejected when the rule is
called, naming the argument. This scenario is tested by
`DocumentStartRule_Check_NullDocument_ThrowsArgumentNullException`.

**DocumentStartRule_Analyze_MarkerMissing_InsertsItBeforeTheLineOfTheFirstToken**: A document without a start marker has
one fix that inserts the marker in front of the line of its first token, with the terminator of the context, and only
documents that lack a marker get one. This scenario is tested by
`DocumentStartRule_Analyze_MarkerMissing_InsertsItBeforeTheLineOfTheFirstToken`,
`DocumentStartRule_Analyze_MarkerMissing_UsesTheTerminatorOfTheContext`,
`DocumentStartRule_Analyze_Documents_AreGivenAMarkerOnlyWhenTheyLackOne`, and
`DocumentStartRule_Fix_MarkerMissing_IsInserted`.

**DocumentStartRule_Analyze_ForbiddenMarkerAlone_DeletesTheLine**: A forbidden marker alone on its line is deleted with
the line, a marker with content is deleted with the blanks after it, and every marker has a fix. This scenario is tested
by `DocumentStartRule_Analyze_ForbiddenMarkerAlone_DeletesTheLine`,
`DocumentStartRule_Analyze_ForbiddenMarkerWithContent_DeletesOnlyTheMarkerAndBlanks`,
`DocumentStartRule_Analyze_ForbiddenMarkers_EveryMarkerHasAFix`, and `DocumentStartRule_Fix_ForbiddenMarker_IsRemoved`.

**DocumentStartRule_Fix_ForbiddenMarkerSeparatingDocuments_IsRefused**: A marker that separates documents, or that
follows a directive, is not removed. This scenario is tested by
`DocumentStartRule_Fix_ForbiddenMarkerSeparatingDocuments_IsRefused` and
`DocumentStartRule_Fix_ForbiddenMarkerAfterDirective_IsRefused`.

**DocumentStartRule_Analyze_Contract_PhaseRelaxationAndNullArguments**: The fixes are in the layout phase without a data
relaxation, the descriptor states the fixability partial, and a null document or context is rejected by the call. This
scenario is tested by `DocumentStartRule_Analyze_Contract_PhaseRelaxationAndNullArguments`.
