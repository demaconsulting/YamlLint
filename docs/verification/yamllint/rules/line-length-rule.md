### LineLengthRule

#### Verification Approach

`LineLengthRule` and its `InlineMappingScanner` are verified with unit tests in `LineLengthRuleTests.cs`. They are pure
and depend only on `SourceDocument` and `OptionReader`, which are real in the tests, so no mocking is used. Long lines
are built with string constructors so that their length is explicit in the test code, and the examples of the yamllint
documentation (a long URL in a nested mapping, and a mapping entry with a long URL) are used as test data. Boundary
values of `max` are covered with a theory, and the recognition of inline mappings is covered both through the rule and
directly with a theory over the forms that the scanner accepts and rejects.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- A line of exactly `max` characters is accepted, one more is reported at column `max + 1` with the message
  `line too long (N > M characters)`; `max` of zero works; the default is 80.
- Characters outside the Basic Multilingual Plane count once, and the line terminator is not counted.
- A line that is one word is accepted by default, also after indentation and a comment or sequence marker, and is
  reported when non-breakable words are disallowed; the marker skip follows yamllint.
- A line of only spaces, and a line with spaces inside, are reported.
- A mapping entry with a scalar value without spaces is accepted only with the inline mapping option, which also
  allows words; flow collections, anchors, tags, comments, quoted values with spaces, and unclosed quotes are reported.
- Invalid values and unknown options are reported together; a `null` document is rejected.
- The fix shortens each long line that can be shortened while every value keeps how it is written, in the wrapping
  phase, to the limit of the option, changes no other line than the paragraph of a folded scalar that holds it, gives
  the reason for a line that it leaves, and the rule states the fixability partial; the wrapping policy is verified in
  *LineWrapper*.

#### Test Scenarios

**LineLengthRule_Check_DefaultLimit_ReportsLinesOverEighty**: With no options the limit is 80. This scenario is tested
by `LineLengthRule_Check_DefaultLimit_ReportsLinesOverEighty`.

**LineLengthRule_Check_MaxBoundary_IsInclusive**: Lengths at and above the limit for several limits, including zero.
This scenario is tested by `LineLengthRule_Check_MaxBoundary_IsInclusive`.

**LineLengthRule_Check_NonBreakableWord_AcceptedByDefault**: A long URL alone, after indentation, after a sequence
marker, and after comment markers is accepted. This scenario is tested by
`LineLengthRule_Check_NonBreakableWord_AcceptedByDefault`.

**LineLengthRule_Check_NonBreakableWordsDisabled_ReportsLongWord**: The same URL is reported when words are not
allowed. This scenario is tested by `LineLengthRule_Check_NonBreakableWordsDisabled_ReportsLongWord`.

**LineLengthRule_Check_SpacesInsideLongLine_IsReported**: A long line with spaces is reported. This scenario is
tested by `LineLengthRule_Check_SpacesInsideLongLine_IsReported`.

**LineLengthRule_Check_MarkerSkip_FollowsYamllint**: Only the marker and one more character are skipped. This
scenario is tested by `LineLengthRule_Check_MarkerSkip_FollowsYamllint`.

**LineLengthRule_Check_OnlySpaces_IsReported**: A long line of spaces is reported. This scenario is tested by
`LineLengthRule_Check_OnlySpaces_IsReported`.

**LineLengthRule_Check_InlineMapping_ReportedUnlessAllowed**: The mapping entry from the documentation is reported by
default and accepted with the inline mapping option. This scenario is tested by
`LineLengthRule_Check_InlineMapping_ReportedUnlessAllowed`.

**LineLengthRule_Check_InlineMappingsImplyWords_AcceptsPlainWord**: The inline mapping option implies the words
option. This scenario is tested by `LineLengthRule_Check_InlineMappingsImplyWords_AcceptsPlainWord`.

**LineLengthRule_Check_InlineMappingForms_AcceptedOrReported**: Forms of mapping entries that are accepted and ones
that are reported. This scenario is tested by `LineLengthRule_Check_InlineMappingForms_AcceptedOrReported`.

**LineLengthRule_InlineMappingScanner_Forms_AreRecognized**: The scanner on keys and values of each kind, comments,
indicators, unclosed quotes, and empty text. This scenario is tested by
`LineLengthRule_InlineMappingScanner_Forms_AreRecognized`.

**LineLengthRule_Check_InvalidEscapeInQuotedValue_StillReportsLongLine**: A long line whose double-quoted value holds
the invalid escape `\q` is reported even when non-breakable inline mappings are allowed, while the same line with a
valid escape is accepted; the scanner also rejects cut-short hexadecimal escapes. This scenario is tested by
`LineLengthRule_Check_InvalidEscapeInQuotedValue_StillReportsLongLine`.

**LineLengthRule_Check_AstralCharacters_CountOnceEach**: Surrogate pairs count once. This scenario is tested by
`LineLengthRule_Check_AstralCharacters_CountOnceEach`.

**LineLengthRule_Check_Terminators_AreNotCounted**: Line feed and carriage return plus line feed are not counted. This
scenario is tested by `LineLengthRule_Check_Terminators_AreNotCounted`.

**LineLengthRule_Check_SeveralLongLines_ReportsEachInOrder**: Each long line is reported in line order. This scenario
is tested by `LineLengthRule_Check_SeveralLongLines_ReportsEachInOrder`.

**LineLengthRule_Check_LastLineWithoutTerminatorAndEmptyText_AreHandled**: An unterminated last line is checked and
the empty text has no findings. This scenario is tested by
`LineLengthRule_Check_LastLineWithoutTerminatorAndEmptyText_AreHandled`.

**LineLengthRule_Create_NoOptionsAndValidOptions_CreatesRule**: The rule is created with defaults and with all
options. This scenario is tested by `LineLengthRule_Create_NoOptionsAndValidOptions_CreatesRule`.

**LineLengthRule_Create_InvalidOptions_ReportsEveryProblem**: A negative limit, a wrong kind, and an unknown option
are reported together. This scenario is tested by `LineLengthRule_Create_InvalidOptions_ReportsEveryProblem`.

**LineLengthRule_Check_NullDocument_ThrowsArgumentNullException**: A `null` document and a `null` line are rejected.
This scenario is tested by `LineLengthRule_Check_NullDocument_ThrowsArgumentNullException`.

**LineLengthRule_Analyze_LongLine_IsFixableOrReportedOnly**: A long line has a fix when it can be shortened and is
reported without one otherwise, with the reason of the planner for a line with a comment behind it or in a literal
block, and a text in which no line is too long has no fix. This scenario is tested by
`LineLengthRule_Analyze_LongLine_IsFixableOrReportedOnly`, `LineLengthRule_Analyze_NothingTooLong_ReturnsNoFixes`,
`LineLengthRule_Fix_NothingToDo_LeavesTheTextUnchanged`, `LineLengthRule_Analyze_InlineComment_HasNoEditsAndAReason`,
and `LineLengthRule_Analyze_LiteralScalarLine_HasNoEditsAndAReason`.

**LineLengthRule_Fix_MaxOption_SetsTheWidth**: The option max decides the width to which lines are shortened, and the
default is 80. This scenario is tested by `LineLengthRule_Fix_MaxOption_SetsTheWidth` and
`LineLengthRule_Fix_DefaultMax_BreaksAtEighty`.

**LineLengthRule_Fix_NonBreakableInlineMappingsAllowed_AcceptsTheLineAndChangesNothing**: A line that the options accept
although it is long is not changed. This scenario is tested by
`LineLengthRule_Fix_NonBreakableInlineMappingsAllowed_AcceptsTheLineAndChangesNothing`.

**LineLengthRule_Analyze_Contract_PhaseRelaxationAndNullArguments**: The fixes are in the wrapping phase without a data
relaxation, the descriptor states the fixability partial, and a null document or context is rejected by the call. This
scenario is tested by `LineLengthRule_Analyze_Contract_PhaseRelaxationAndNullArguments`.
