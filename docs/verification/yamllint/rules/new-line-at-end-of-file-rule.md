### NewLineAtEndOfFileRule

#### Verification Approach

`NewLineAtEndOfFileRule` is verified with unit tests in `NewLineAtEndOfFileRuleTests.cs`. The rule is pure and depends
only on `SourceDocument` and `OptionReader`, which are real in the tests, so no mocking is used. The tests build
documents with the `Yaml` helper, which makes line endings and a missing final line feed explicit, create the rule
through its descriptor, and assert on the findings.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- A document that ends with a line feed or a carriage return and line feed, and the empty text, give no findings.
- A non-empty document that does not end with a line terminator is reported once, on the last line, in the column
  after its last character, with the message `no new line character at the end of file`; this includes a last
  line of only spaces and a single line.
- Columns count code points; a final lone carriage return is not a terminator.
- An option is reported as unknown; a `null` document is rejected.

#### Test Scenarios

**NewLineAtEndOfFileRule_Check_EndsWithLineFeed_ReportsNothing**: A final line feed gives no finding. This scenario
is tested by `NewLineAtEndOfFileRule_Check_EndsWithLineFeed_ReportsNothing`.

**NewLineAtEndOfFileRule_Check_EndsWithCrlf_ReportsNothing**: A final carriage return and line feed gives no finding.
This scenario is tested by `NewLineAtEndOfFileRule_Check_EndsWithCrlf_ReportsNothing`.

**NewLineAtEndOfFileRule_Check_MissingFinalNewline_ReportsLastLineAfterLastCharacter**: A missing final terminator is
reported on the last line after its last character. This scenario is tested by
`NewLineAtEndOfFileRule_Check_MissingFinalNewline_ReportsLastLineAfterLastCharacter`.

**NewLineAtEndOfFileRule_Check_EmptyText_ReportsNothing**: The empty text gives no finding. This scenario is tested
by `NewLineAtEndOfFileRule_Check_EmptyText_ReportsNothing`.

**NewLineAtEndOfFileRule_Check_WhitespaceOnlyLastLine_IsReported**: A last line of only spaces without a terminator
is reported. This scenario is tested by `NewLineAtEndOfFileRule_Check_WhitespaceOnlyLastLine_IsReported`.

**NewLineAtEndOfFileRule_Check_SingleLineWithoutTerminator_IsReported**: A one-line document without a terminator is
reported. This scenario is tested by `NewLineAtEndOfFileRule_Check_SingleLineWithoutTerminator_IsReported`.

**NewLineAtEndOfFileRule_Check_LoneCarriageReturnAndAstralCharacter_ColumnCountsCodePoints**: A final carriage
return without a line feed is not a terminator, and the column counts code points. This scenario is tested by
`NewLineAtEndOfFileRule_Check_LoneCarriageReturnAndAstralCharacter_ColumnCountsCodePoints`.

**NewLineAtEndOfFileRule_Create_Options_AcceptsNoneAndRejectsAny**: No options create the rule, any option is
reported as unknown, and a `null` document is rejected. This scenario is tested by
`NewLineAtEndOfFileRule_Create_Options_AcceptsNoneAndRejectsAny`.
