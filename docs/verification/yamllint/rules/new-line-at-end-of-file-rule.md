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
- The fix appends the line terminator that the document uses to a text that lacks a final one, never changes the data
  or the style of a scalar, refuses a block scalar whose value the line break would change with a reason, and the rule
  states the fixability partial.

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

**NewLineAtEndOfFileRule_Analyze_MissingFinalTerminator_AppendsTheContextTerminator**: A text without a final terminator
has one fix that appends the terminator of the context, the terminator that the document uses is the one that is
written, and a text with a final terminator has no fix. This scenario is tested by
`NewLineAtEndOfFileRule_Analyze_MissingFinalTerminator_AppendsTheContextTerminator`,
`NewLineAtEndOfFileRule_Analyze_ContextOfDocument_UsesTheDocumentsTerminator`,
`NewLineAtEndOfFileRule_Analyze_FinalTerminatorPresent_ReturnsNoFixes`, and
`NewLineAtEndOfFileRule_Fix_MissingFinalTerminator_IsAppended`.

**NewLineAtEndOfFileRule_Fix_BlockScalarAtEndOfText_IsRefusedAndReported**: A text that ends in a block scalar `|`, `>`,
`|+`, or `>+` whose value the final line break would change is left as it is, in the same style, with the finding
refused with the reason and remaining, and the rule gives no edits for it; one whose value does not change (`|-`,
`>-`, a plain or quoted scalar) keeps its form and gets the line break. This scenario is tested by
`NewLineAtEndOfFileRule_Fix_BlockScalarAtEndOfText_IsRefusedAndReported`,
`NewLineAtEndOfFileRule_Analyze_BlockScalarAtEndOfText_HasNoFixAndAReason`,
`NewLineAtEndOfFileRule_Fix_StrippedBlockScalarAtEndOfText_KeepsItsForm`, and
`NewLineAtEndOfFileRule_Fix_MultiLineScalarAtEndOfText_KeepsItsForm`.

**NewLineAtEndOfFileRule_Analyze_Contract_PhaseRelaxationAndNullArguments**: The fix is in the layout phase without a
data relaxation, the descriptor states the fixability partial, and a null document or context is rejected by the call.
This scenario is tested by `NewLineAtEndOfFileRule_Analyze_Contract_PhaseRelaxationAndNullArguments`.
