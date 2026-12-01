### TrailingSpacesRule

#### Verification Approach

`TrailingSpacesRule` is verified with unit tests in `TrailingSpacesRuleTests.cs`. The rule is pure and depends only on
`SourceDocument` and `OptionReader`, which are real in the tests, so no mocking is used. The tests build documents
with the `Yaml` helper, which makes trailing spaces, tabs, carriage returns, and a missing final line feed explicit
in the test code, create the rule through its descriptor, and assert on the findings (line, column, and message).

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- Lines without trailing whitespace, and the empty text, give no findings.
- A trailing space or tab is reported once per line, at the column of the first character of the trailing run, with
  the message `trailing spaces`; a whitespace-only line is reported at column 1.
- The carriage return of a carriage return and line feed terminator is not reported; a last line without a terminator
  is checked.
- A run that starts with a form feed is not reported, as in yamllint.
- Columns count a character outside the Basic Multilingual Plane once.
- An option is reported as unknown; a `null` document is rejected.

#### Test Scenarios

**TrailingSpacesRule_Check_NoTrailingSpaces_ReportsNothing**: Clean lines, an empty line, and inner spaces give no
finding. This scenario is tested by `TrailingSpacesRule_Check_NoTrailingSpaces_ReportsNothing`.

**TrailingSpacesRule_Check_TrailingSpace_ReportsColumnOfFirstTrailingCharacter**: One trailing space is reported at
its line and column. This scenario is tested by
`TrailingSpacesRule_Check_TrailingSpace_ReportsColumnOfFirstTrailingCharacter`.

**TrailingSpacesRule_Check_TrailingTab_IsReported**: A trailing tab is reported like a space. This scenario is tested
by `TrailingSpacesRule_Check_TrailingTab_IsReported`.

**TrailingSpacesRule_Check_MixedRun_ReportsOnceAtStartOfRun**: A run of spaces and tabs is one finding at its start.
This scenario is tested by `TrailingSpacesRule_Check_MixedRun_ReportsOnceAtStartOfRun`.

**TrailingSpacesRule_Check_WhitespaceOnlyLine_ReportsColumnOne**: Lines of spaces, tabs, or both are reported at
column 1. This scenario is tested by `TrailingSpacesRule_Check_WhitespaceOnlyLine_ReportsColumnOne`.

**TrailingSpacesRule_Check_LastLineWithoutTerminator_IsChecked**: A last line without a terminator is checked. This
scenario is tested by `TrailingSpacesRule_Check_LastLineWithoutTerminator_IsChecked`.

**TrailingSpacesRule_Check_CrlfLines_CarriageReturnIsNotTrailing**: With carriage return and line feed terminators
only the line with a space is reported. This scenario is tested by
`TrailingSpacesRule_Check_CrlfLines_CarriageReturnIsNotTrailing`.

**TrailingSpacesRule_Check_SeveralLines_ReportsEachInOrder**: Each offending line is reported, in line order. This
scenario is tested by `TrailingSpacesRule_Check_SeveralLines_ReportsEachInOrder`.

**TrailingSpacesRule_Check_FormFeedInRun_FollowsYamllintRule**: A whitespace run that starts with a form feed is not
reported, while one that starts with a space is. This scenario is tested by
`TrailingSpacesRule_Check_FormFeedInRun_FollowsYamllintRule`.

**TrailingSpacesRule_Check_AstralCharacterBeforeSpaces_ColumnCountsCodePoints**: The column counts a surrogate pair
once. This scenario is tested by `TrailingSpacesRule_Check_AstralCharacterBeforeSpaces_ColumnCountsCodePoints`.

**TrailingSpacesRule_Check_EmptyText_ReportsNothing**: The empty text gives no finding. This scenario is tested by
`TrailingSpacesRule_Check_EmptyText_ReportsNothing`.

**TrailingSpacesRule_Create_Options_AcceptsNoneAndRejectsAny**: No options create the rule; any option is reported as
unknown. This scenario is tested by `TrailingSpacesRule_Create_Options_AcceptsNoneAndRejectsAny`.

**TrailingSpacesRule_Check_NullDocument_ThrowsArgumentNullException**: A `null` document is rejected when the method
is called. This scenario is tested by `TrailingSpacesRule_Check_NullDocument_ThrowsArgumentNullException`.
