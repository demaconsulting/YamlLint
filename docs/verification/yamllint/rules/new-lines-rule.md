### NewLinesRule

#### Verification Approach

`NewLinesRule` is verified with unit tests in `NewLinesRuleTests.cs`. The rule is pure and depends only on
`SourceDocument` and `OptionReader`, which are real in the tests, so no mocking is used. Documents are built with
literal line terminators or the `Yaml` helper, the rule is created through its descriptor with the option `type`, and
the findings are asserted. The `platform` scenario builds its documents from `Environment.NewLine`, so it checks the
behavior of the machine that runs the test on every operating system of the build matrix.

#### Test Environment

N/A - standard test environment. The scenario for `platform` depends on the operating system in the way the rule
does.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- With `unix` (the default), line feeds comply and a carriage return and line feed is reported; with `dos` the
  reverse; the message shows the expected terminator written with backslashes.
- Only the first mismatching line of a document is reported, in the column after its last character.
- A last line without a terminator, and a document without terminators, give no finding.
- `platform` expects `Environment.NewLine`.
- An unknown value, a value of the wrong kind, a different case, and an unknown option are reported together;
  a `null` document is rejected.

#### Test Scenarios

**NewLinesRule_Check_UnixWithLineFeeds_ReportsNothing**: Line feeds comply with `unix` and with the default. This
scenario is tested by `NewLinesRule_Check_UnixWithLineFeeds_ReportsNothing`.

**NewLinesRule_Check_UnixWithCrlf_ReportsFirstMismatch**: A carriage return and line feed is reported with `unix`.
This scenario is tested by `NewLinesRule_Check_UnixWithCrlf_ReportsFirstMismatch`.

**NewLinesRule_Check_DosWithCrlf_ReportsNothing**: Carriage return and line feed terminators comply with `dos`. This
scenario is tested by `NewLinesRule_Check_DosWithCrlf_ReportsNothing`.

**NewLinesRule_Check_DosWithLineFeed_ReportsMismatch**: A line feed is reported with `dos`, with the expected
terminator shown. This scenario is tested by `NewLinesRule_Check_DosWithLineFeed_ReportsMismatch`.

**NewLinesRule_Check_MixedTerminators_ReportsOnlyFirstMismatch**: A mixed document gives one finding, at the first
mismatching line. This scenario is tested by `NewLinesRule_Check_MixedTerminators_ReportsOnlyFirstMismatch`.

**NewLinesRule_Check_NoTerminatorAtAll_ReportsNothing**: A single unterminated line and the empty text give no
finding for any type. This scenario is tested by `NewLinesRule_Check_NoTerminatorAtAll_ReportsNothing`.

**NewLinesRule_Check_UnterminatedLastLine_IsNotMismatch**: An unterminated last line is not a mismatch. This
scenario is tested by `NewLinesRule_Check_UnterminatedLastLine_IsNotMismatch`.

**NewLinesRule_Check_Platform_ExpectsEnvironmentNewLine**: With `platform` the terminator of the machine complies
and the other one is reported. This scenario is tested by `NewLinesRule_Check_Platform_ExpectsEnvironmentNewLine`.

**NewLinesRule_Check_AstralCharacter_ColumnCountsCodePoints**: The column counts a surrogate pair once. This scenario
is tested by `NewLinesRule_Check_AstralCharacter_ColumnCountsCodePoints`.

**NewLinesRule_Create_InvalidOptions_ReportsEveryProblem**: An unknown type is reported with the allowed values, and
a wrong kind and an unknown option are reported together. This scenario is tested by
`NewLinesRule_Create_InvalidOptions_ReportsEveryProblem`.

**NewLinesRule_Create_IdentifierCaseAndNullDocument_AreChecked**: The identifier is `new-lines`, a type with another
case is rejected, and a `null` document is rejected. This scenario is tested by
`NewLinesRule_Create_IdentifierCaseAndNullDocument_AreChecked`.
