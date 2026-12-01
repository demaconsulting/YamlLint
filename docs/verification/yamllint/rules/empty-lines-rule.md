### EmptyLinesRule

#### Verification Approach

`EmptyLinesRule` is verified with unit tests in `EmptyLinesRuleTests.cs`. The rule is pure and depends only on
`SourceDocument` and `OptionReader`, which are real in the tests, so no mocking is used. Documents are built with the
`Yaml` helper from lines, so that blank lines and their terminators are explicit, and the expected counts follow the
algorithm of yamllint. Theories cover the boundary of each of the three limits, the precedence of the start and end
limits over `max`, and the special cases (a document of only blank lines, and a document of one terminator).

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- A run of blank lines is accepted up to the limit and reported once above it, on its last blank line, at column 1,
  with the message `too many blank lines (N > M)`; the default limit is 2.
- Blank lines at the start use `max-start` and at the end `max-end`, both taking precedence over `max`; a document of
  only blank lines uses the end limit; a document of one line terminator is accepted.
- Blank lines with carriage return and line feed terminators, and runs of mixed terminators, are counted; lines of
  spaces are not blank.
- Invalid values and unknown options are reported together; a `null` document is rejected.

#### Test Scenarios

**EmptyLinesRule_Check_NoBlankLines_ReportsNothing**: A document without blank lines has no findings. This scenario is
tested by `EmptyLinesRule_Check_NoBlankLines_ReportsNothing`.

**EmptyLinesRule_Check_MaxBoundary_ReportsRunAtLastBlankLine**: Runs of zero to four blank lines for several limits.
This scenario is tested by `EmptyLinesRule_Check_MaxBoundary_ReportsRunAtLastBlankLine`.

**EmptyLinesRule_Check_DefaultMax_AllowsTwoAndReportsThree**: The default limit allows two blank lines and reports
three. This scenario is tested by `EmptyLinesRule_Check_DefaultMax_AllowsTwoAndReportsThree`.

**EmptyLinesRule_Check_SeveralRuns_ReportsEachOnce**: Each run that is too long is reported once. This scenario is
tested by `EmptyLinesRule_Check_SeveralRuns_ReportsEachOnce`.

**EmptyLinesRule_Check_StartBlankLines_UseMaxStart**: Blank lines at the start use `max-start`, whatever `max` is.
This scenario is tested by `EmptyLinesRule_Check_StartBlankLines_UseMaxStart`.

**EmptyLinesRule_Check_EndBlankLines_UseMaxEnd**: Blank lines at the end use `max-end`, whatever `max` is. This
scenario is tested by `EmptyLinesRule_Check_EndBlankLines_UseMaxEnd`.

**EmptyLinesRule_Check_OnlyBlankLines_EndLimitWinsOverStartLimit**: A document of blank lines uses the end limit. This
scenario is tested by `EmptyLinesRule_Check_OnlyBlankLines_EndLimitWinsOverStartLimit`.

**EmptyLinesRule_Check_DocumentOfOneTerminator_IsAccepted**: A document that consists of one line feed, or one
carriage return and line feed, is accepted. This scenario is tested by
`EmptyLinesRule_Check_DocumentOfOneTerminator_IsAccepted`.

**EmptyLinesRule_Check_CrlfBlankLines_AreCounted**: Blank lines with carriage return and line feed are counted. This
scenario is tested by `EmptyLinesRule_Check_CrlfBlankLines_AreCounted`.

**EmptyLinesRule_Check_MixedTerminatorsInRun_AreCountedTogether**: A run with mixed terminators is counted and
reported once. This scenario is tested by `EmptyLinesRule_Check_MixedTerminatorsInRun_AreCountedTogether`.

**EmptyLinesRule_Check_WhitespaceOnlyLines_AreNotBlank**: Lines of spaces are not blank. This scenario is tested by
`EmptyLinesRule_Check_WhitespaceOnlyLines_AreNotBlank`.

**EmptyLinesRule_Check_EmptyTextAndUnterminatedLastLine_ReportNothing**: The empty text and an unterminated last line
have no findings. This scenario is tested by
`EmptyLinesRule_Check_EmptyTextAndUnterminatedLastLine_ReportNothing`.

**EmptyLinesRule_Create_NoOptionsAndValidOptions_CreatesRule**: The rule is created with defaults and with all
options. This scenario is tested by `EmptyLinesRule_Create_NoOptionsAndValidOptions_CreatesRule`.

**EmptyLinesRule_Create_InvalidOptions_ReportsEveryProblem**: A negative limit, a wrong kind, and an unknown option
are reported together. This scenario is tested by `EmptyLinesRule_Create_InvalidOptions_ReportsEveryProblem`.

**EmptyLinesRule_Create_SingleInvalidOption_ReportsThatOption**: Each of `max`, `max-start`, and `max-end`, given a
negative number or text on its own, is reported by name with the accepted range. This scenario is tested by
`EmptyLinesRule_Create_SingleInvalidOption_ReportsThatOption`.

**EmptyLinesRule_Check_NoOptions_AppliesEachDocumentedDefault**: With no option, two blank lines inside the document
are accepted, three are reported against a limit of 2, and one blank line at the start or the end is reported
against a limit of 0. This scenario is tested by `EmptyLinesRule_Check_NoOptions_AppliesEachDocumentedDefault`.

**EmptyLinesRule_Check_NullDocument_ThrowsArgumentNullException**: A `null` document is rejected. This scenario is
tested by `EmptyLinesRule_Check_NullDocument_ThrowsArgumentNullException`.
