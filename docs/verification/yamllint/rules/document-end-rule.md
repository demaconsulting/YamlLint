### DocumentEndRule

#### Verification Approach

`DocumentEndRule` is verified with unit tests in `DocumentEndRuleTests.cs`. The rule depends on `SourceDocument`
(with its token view and its lines) and `OptionReader`, which are real in the tests, so no mocking is used. The tests
build documents with the `Yaml` helper, which makes line endings and a missing final line feed explicit, create the
rule through its descriptor, and assert on the findings. The expected findings are the output of yamllint 1.38 for
the same texts, which was compared with the tool on those texts and on generated variants of the YAML files of the
repository; the one deliberate difference, line 1 instead of line 0 for a single line without a line break, is
tested separately. Directive comments are applied by the linting engine and are verified in its tests.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- By default a document that ends the text without the marker is reported once, as `missing document end "..."`, at
  column 1 of the last line of the text, which is the line of the last line feed and never before line 1.
- A document that is followed by a start marker without an end marker is reported at the line of that marker, and a
  start marker after a start marker, or after a document, at the end of the text is reported twice at one position.
- A document with the marker, a directive before a start marker, and text without content give no finding.
- With `present` off, each end marker is reported as `found forbidden document end "..."` at its position.
- The option accepts a boolean only, defaults to `true`, and every invalid or unknown option is reported together,
  naming the option.
- Line feed and carriage return line feed endings and astral characters do not change the findings.
- A syntax error does not stop the rule from checking the text before it, and a `null` document is rejected.
- The fix inserts a missing end marker in front of the next start marker or at the end of the text, removes a forbidden
  marker, leaves a needed separator alone, and the rule states the fixability partial.

#### Test Scenarios

**DocumentEndRule_Check_NoOptions_RequiresMarkerAndReportsLastLine**: A document with a start marker and without an
end marker is reported at column 1 of the last line. This scenario is tested by
`DocumentEndRule_Check_NoOptions_RequiresMarkerAndReportsLastLine`.

**DocumentEndRule_Check_EndOfText_ReportsLineOfLastLineFeed**: Eight texts, with and without a final line break, with
a directive, and with trailing blank lines, are reported on the line of the last line feed. This scenario is tested
by `DocumentEndRule_Check_EndOfText_ReportsLineOfLastLineFeed`.

**DocumentEndRule_Check_SingleLineWithoutLineBreak_IsReportedOnLineOne**: A single line without a line break is
reported on line 1, where yamllint reports line 0. This scenario is tested by
`DocumentEndRule_Check_SingleLineWithoutLineBreak_IsReportedOnLineOne`.

**DocumentEndRule_Check_MarkerPresent_ReportsNothing**: Four documents that end with the marker, with and without a
final line break and in several documents, give no finding. This scenario is tested by
`DocumentEndRule_Check_MarkerPresent_ReportsNothing`.

**DocumentEndRule_Check_NoContent_ReportsNothing**: Empty text, blank lines, and comments give no finding, with the
marker required or forbidden. This scenario is tested by `DocumentEndRule_Check_NoContent_ReportsNothing`.

**DocumentEndRule_Check_DocumentFollowedByDocument_ReportsAtNextMarker**: Four streams are reported at the start
markers that follow a document without an end marker, and at the end of the text. This scenario is tested by
`DocumentEndRule_Check_DocumentFollowedByDocument_ReportsAtNextMarker`.

**DocumentEndRule_Check_EmptyDocumentAtEnd_ReportsTwiceAtSamePosition**: A start marker at the end of the text is
reported twice at one position, after a document and after another marker. This scenario is tested by
`DocumentEndRule_Check_EmptyDocumentAtEnd_ReportsTwiceAtSamePosition`.

**DocumentEndRule_Check_DirectiveBeforeMarker_NeedsNoEndMarkerBeforeIt**: A directive between an end marker and a
start marker gives no finding. This scenario is tested by
`DocumentEndRule_Check_DirectiveBeforeMarker_NeedsNoEndMarkerBeforeIt`.

**DocumentEndRule_Check_PresentFalse_ReportsEachMarker**: Seven texts with the marker forbidden report each end
marker and nothing for text without one. This scenario is tested by
`DocumentEndRule_Check_PresentFalse_ReportsEachMarker`.

**DocumentEndRule_Check_PresentTrue_BehavesAsDefault**: Setting the option to `true` gives the same finding as the
default. This scenario is tested by `DocumentEndRule_Check_PresentTrue_BehavesAsDefault`.

**DocumentEndRule_Check_CrlfAndLf_GiveSameFindings**: Three documents give the same findings with both line
endings, with the marker required and forbidden. This scenario is tested by
`DocumentEndRule_Check_CrlfAndLf_GiveSameFindings`.

**DocumentEndRule_Check_AstralCharacter_DoesNotShiftTheLine**: A comment with an astral character does not shift
the line of the finding. This scenario is tested by `DocumentEndRule_Check_AstralCharacter_DoesNotShiftTheLine`.

**DocumentEndRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError**: A second document that has an unclosed
quote is checked up to the error: the missing end before its start marker is reported, and no end of the text is.
This scenario is tested by `DocumentEndRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError`.

**DocumentEndRule_Create_NoOptions_CreatesRuleWithId**: No options create the rule with the identifier
`document-end` and without problems. This scenario is tested by `DocumentEndRule_Create_NoOptions_CreatesRuleWithId`.

**DocumentEndRule_Create_PresentOfWrongKind_ReportsOptionProblem**: An integer, text, a quoted word, and a list are
rejected with the problem `option "present" must be true or false`. This scenario is tested by
`DocumentEndRule_Create_PresentOfWrongKind_ReportsOptionProblem`.

**DocumentEndRule_Create_UnknownAndInvalidOptions_AreReportedTogether**: An unknown option and an invalid value are
both reported, and the unknown one lists the allowed option. This scenario is tested by
`DocumentEndRule_Create_UnknownAndInvalidOptions_AreReportedTogether`.

**DocumentEndRule_Check_NullDocument_ThrowsArgumentNullException**: A `null` document is rejected when the rule is
called, naming the argument. This scenario is tested by
`DocumentEndRule_Check_NullDocument_ThrowsArgumentNullException`.

**DocumentEndRule_Analyze_MarkerMissingAtEndOfText_AppendsIt**: A missing end marker is appended at the end of the text,
or inserted in front of the next start marker, and only documents that lack a marker get one. This scenario is tested by
`DocumentEndRule_Analyze_MarkerMissingAtEndOfText_AppendsIt`,
`DocumentEndRule_Analyze_MarkerMissingBeforeNextDocument_InsertsItInFrontOfTheStartMarker`,
`DocumentEndRule_Analyze_Documents_AreGivenAnEndMarkerOnlyWhenTheyLackOne`, and
`DocumentEndRule_Fix_MarkerMissing_IsAdded`.

**DocumentEndRule_Analyze_ForbiddenMarker_IsDeleted**: A forbidden marker is deleted, and a text without one has no fix.
This scenario is tested by `DocumentEndRule_Analyze_ForbiddenMarker_IsDeleted`,
`DocumentEndRule_Analyze_ForbiddenAndNoMarker_ReturnsNoFixes`, and `DocumentEndRule_Fix_ForbiddenMarker_IsRemoved`.

**DocumentEndRule_Fix_ForbiddenMarkerBeforeBareDocument_IsRefused**: A marker in front of a document that has no start
marker is not removed: the text is a syntax error for yamllint, so the fixing engine does not change it and reports the
`syntax` problem. This scenario is tested by `DocumentEndRule_Fix_ForbiddenMarkerBeforeBareDocument_IsRefused`.

**DocumentEndRule_Analyze_Contract_PhaseRelaxationAndNullArguments**: The fixes are in the layout phase without a data
relaxation, the descriptor states the fixability partial, and a null document or context is rejected by the call. This
scenario is tested by `DocumentEndRule_Analyze_Contract_PhaseRelaxationAndNullArguments`.
