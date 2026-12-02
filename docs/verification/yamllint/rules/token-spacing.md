### TokenSpacing

#### Verification Approach

`TokenSpacing` is verified with unit tests in `TokenSpacingTests.cs`. The unit depends on `TokenStream`, which is real
in the tests, so no mocking is used. The tests read the tokens of small documents through `SourceDocument`, pick two
neighboring tokens by kind, and assert on the finding that the measurement returns, so the number of spaces between
the tokens is exactly the number in the text. The expected positions are those that yamllint 1.38 reports for the same
gaps.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- A gap with more characters than the maximum is reported with the message for too many, at the last character before
  the second token; a gap with fewer than the minimum is reported with the message for too few, at the second token.
- A gap that is equal to a limit, or between the limits, is not reported, and a limit of -1 switches that direction
  off.
- Tokens that are not on the same line are never reported.
- When both limits are violated the finding is the one for too many.
- A null argument, or an index outside the tokens, is rejected with the matching exception and parameter name.
- The neighbors of a token are the adjacent tokens, with none before the first or after the last.
- `Evaluate` gives the finding of `Between` together with the edit that replaces the gap by the limit that is violated,
  and no edit when the gap holds more than blanks.

#### Test Scenarios

**TokenSpacing_Between_MoreThanMaximum_ReportsAtLastSpace**: More characters than the maximum are reported at the last
character before the second token, with the message for too many. This scenario is tested by
`TokenSpacing_Between_MoreThanMaximum_ReportsAtLastSpace`.

**TokenSpacing_Between_FewerThanMinimum_ReportsAtSecondToken**: Fewer characters than the minimum are reported at the
second token, with the message for too few. This scenario is tested by
`TokenSpacing_Between_FewerThanMinimum_ReportsAtSecondToken`.

**TokenSpacing_Between_GapWithinLimits_ReportsNothing**: A gap equal to a limit is accepted, for both limits. This
scenario is tested by `TokenSpacing_Between_GapWithinLimits_ReportsNothing`.

**TokenSpacing_Between_LimitsOff_ReportsNothing**: A limit of -1 switches that direction off. This scenario is tested
by `TokenSpacing_Between_LimitsOff_ReportsNothing`.

**TokenSpacing_Between_TokensOnDifferentLines_ReportsNothing**: Two tokens that are not on the same line are never
reported. This scenario is tested by `TokenSpacing_Between_TokensOnDifferentLines_ReportsNothing`.

**TokenSpacing_Between_BlockScalarBeforeToken_ReportsNothing**: A block scalar followed by a token on the next line,
such as an explicit value indicator, is never reported. This scenario is tested by
`TokenSpacing_Between_BlockScalarBeforeToken_ReportsNothing`.

**TokenSpacing_Between_BothLimitsViolated_ReportsTooMany**: When the gap violates both limits, the maximum is
reported. This scenario is tested by `TokenSpacing_Between_BothLimitsViolated_ReportsTooMany`.

**TokenSpacing_Between_NullArgument_ThrowsArgumentNullException**: A null argument is rejected. This scenario is
tested by `TokenSpacing_Between_NullArgument_ThrowsArgumentNullException`.

**TokenSpacing_PreviousAndNext_GiveTheNeighbors**: The neighbors of a token are the tokens next to it, and the ends
have none. This scenario is tested by `TokenSpacing_PreviousAndNext_GiveTheNeighbors`.

**TokenSpacing_PreviousAndNext_InvalidArguments_Throw**: A null stream or an index outside the tokens is rejected.
This scenario is tested by `TokenSpacing_PreviousAndNext_InvalidArguments_Throw`.

**TokenSpacing_Evaluate_GapWithinLimits_ReturnsNull**: A gap within the limits, and tokens on different lines, give
neither a finding nor an edit. This scenario is tested by `TokenSpacing_Evaluate_GapWithinLimits_ReturnsNull` and
`TokenSpacing_Evaluate_TokensOnDifferentLines_ReturnsNull`.

**TokenSpacing_Evaluate_MoreThanMaximum_ReplacesTheGapByTheMaximum**: A gap that is too wide gets the edit that replaces
it by the maximum, a gap that is too narrow the edit that widens it to the minimum, the violated limit is the target
when both are set, and offsets stay right with carriage returns and surrogate pairs. This scenario is tested by
`TokenSpacing_Evaluate_MoreThanMaximum_ReplacesTheGapByTheMaximum`,
`TokenSpacing_Evaluate_FewerThanMinimum_WidensTheGapToTheMinimum`,
`TokenSpacing_Evaluate_BothLimits_TargetsTheViolatedLimit`, and
`TokenSpacing_Evaluate_CarriageReturnsAndSurrogatePairs_KeepOffsetsRight`.

**TokenSpacing_Evaluate_GapThatIsNotBlank_ReturnsFindingWithoutEdits**: A gap that holds more than spaces and tabs, and
a second token that is before the first, give the finding without an edit. This scenario is tested by
`TokenSpacing_Evaluate_GapThatIsNotBlank_ReturnsFindingWithoutEdits` and
`TokenSpacing_Evaluate_SecondTokenBeforeFirst_ReturnsFindingWithoutEdits`.

**TokenSpacing_Evaluate_NullArguments_ThrowArgumentNullException**: Null arguments are rejected. This scenario is tested
by `TokenSpacing_Evaluate_NullArguments_ThrowArgumentNullException`.
