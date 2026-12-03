### ProblemFormatter

#### Verification Approach

`ProblemFormatter` is verified with unit tests defined in `ProblemFormatterTests.cs`. Each test
builds a `LintResult` from `LintProblem` records, creates a real `Context` for the format under
test, calls `ProblemFormatter.Write` or `WriteFileList`, and compares the redirected console output
with the expected text (golden output for the text formats; `JsonDocument` for the JSON format).
Line endings are normalized, because the console writes the line ending of the platform. No mocking
is applied.

#### Test Environment

N/A - standard test environment. The tests redirect the console and therefore run in the
sequential test collection.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- Each format has exactly the documented shape.
- Special characters are escaped as the workflow command syntax requires.
- The JSON output always parses and states the summary, the problems, the failures, and the help
  commands.
- `--no-warnings` leaves warnings out of every format, including the counts.
- The JSON output states `fixable` and `unsafeFixable` for every problem, the number of unsafe fixable problems in the
  summary, and, for a fix run, the `fix` object, with the diff of each
  changed file for a dry run only.

#### Test Scenarios

**ProblemFormatter_Write_StandardFormat_GroupsByFileWithSummaryAndRuleHelp**: A result with an
error and a warning in one file and an error in another is written in the standard format; the
output is the grouped, aligned text, a summary, `Rule help:` with one command per distinct rule in
alphabetical order, and the pointer to all topics. This scenario is tested by
`ProblemFormatter_Write_StandardFormat_GroupsByFileWithSummaryAndRuleHelp`.

**ProblemFormatter_Write_StandardFormatWithoutProblems_WritesNothing**: A clean result prints
nothing. This scenario is tested by
`ProblemFormatter_Write_StandardFormatWithoutProblems_WritesNothing`.

**ProblemFormatter_Write_StandardFormatSingleProblem_UsesSingularNouns**: One error gives `1
problem: 1 error, 0 warnings in 1 file`. This scenario is tested by
`ProblemFormatter_Write_StandardFormatSingleProblem_UsesSingularNouns`.

**ProblemFormatter_Write_MessageWithLineBreaks_StaysOnOneLine**: A message with CRLF and LF is
written on one line in the standard and parsable formats. This scenario is tested by
`ProblemFormatter_Write_MessageWithLineBreaks_StaysOnOneLine`.

**ProblemFormatter_Write_ParsableFormat_WritesOneLinePerProblem**: The output is exactly one
`file:line:col: [level] message (rule)` line per problem and nothing else. This scenario is tested
by `ProblemFormatter_Write_ParsableFormat_WritesOneLinePerProblem`.

**ProblemFormatter_Write_GitHubFormat_WritesAnnotationPerProblem**: The output is one `::error` or
`::warning` command per problem with `file`, `line`, `col`, and `title`. This scenario is tested by
`ProblemFormatter_Write_GitHubFormat_WritesAnnotationPerProblem`.

**ProblemFormatter_Write_GitHubFormatWithSpecialCharacters_EscapesPropertiesAndData**: A file name
with `,` and `:` and a message with `%`, CRLF, `,`, and `:` are escaped; properties escape the
colon and the comma, data does not. This scenario is tested by
`ProblemFormatter_Write_GitHubFormatWithSpecialCharacters_EscapesPropertiesAndData`.

**ProblemFormatter_Escape_SpecialCharacters_ProducesPercentEncoding**: Plain text, a percent sign,
line breaks, colon and comma, and an existing escape are escaped by `EscapeData` and
`EscapeProperty` as documented, without double escaping. This scenario is tested by
`ProblemFormatter_Escape_SpecialCharacters_ProducesPercentEncoding`.

**ProblemFormatter_Escape_PropertyAndDataCharacters_EscapeColonAndCommaOnlyInProperties**: The text `a:b,c%` is escaped
by `EscapeProperty` to `a%3Ab%2Cc%25` and by `EscapeData` to `a:b,c%25`. This scenario is tested by
`ProblemFormatter_Escape_PropertyAndDataCharacters_EscapeColonAndCommaOnlyInProperties`.

**ProblemFormatter_Write_JsonFormat_WritesSummaryProblemsAndHelpCommands**: The JSON output has the
tool, version, every summary field, every problem field including `helpCommand`, an empty
`failures` array, and the `help` commands. This scenario is tested by
`ProblemFormatter_Write_JsonFormat_WritesSummaryProblemsAndHelpCommands`.

**ProblemFormatter_Write_JsonFormat_KeepsReadableCharactersInMessages**: `>` is not written as a
`\u003E` escape and the object has no carriage return. This scenario is tested by
`ProblemFormatter_Write_JsonFormat_KeepsReadableCharactersInMessages`.

**ProblemFormatter_Write_JsonFormatWithFailures_ListsFailuresWithOptionalPositions**: A
configuration failure with a position and a file failure without one are listed; the unknown
position is omitted and `summary.failures` is 2. This scenario is tested by
`ProblemFormatter_Write_JsonFormatWithFailures_ListsFailuresWithOptionalPositions`.

**ProblemFormatter_Write_JsonFormatWithoutProblems_WritesCompleteObject**: A clean result gives a
complete object with empty arrays, the files checked, and exit code 0. This scenario is tested by
`ProblemFormatter_Write_JsonFormatWithoutProblems_WritesCompleteObject`.

**ProblemFormatter_Write_NoWarnings_OmitsWarnings**: With `--no-warnings`, the warning is missing
from each of the four formats, and the standard summary and the JSON counts exclude it. This
scenario is tested by `ProblemFormatter_Write_NoWarnings_OmitsWarnings`.

**ProblemFormatter_Write_OnlyWarningsWithNoWarnings_WritesNothing**: A result with only a warning
prints nothing with `--no-warnings`. This scenario is tested by
`ProblemFormatter_Write_OnlyWarningsWithNoWarnings_WritesNothing`.

**ProblemFormatter_Write_RepeatedRule_HintsNameRuleOnce**: Two problems of one rule produce one
help command for it. This scenario is tested by
`ProblemFormatter_Write_RepeatedRule_HintsNameRuleOnce`.

**ProblemFormatter_RuleHelpCommand_RuleId_ReturnsHelpCommand**: The command for `line-length` is
`yamllint help line-length`. This scenario is tested by
`ProblemFormatter_RuleHelpCommand_RuleId_ReturnsHelpCommand`.

**ProblemFormatter_WriteFileList_StandardFormat_WritesOnePathPerLine** and
**ProblemFormatter_WriteFileList_JsonFormat_WritesJsonArray**: The selected files are written as
one display path per line, or as a JSON array with `--format json`. These scenarios are tested by
the tests of the same names.

**ProblemFormatter_Write_NullArguments_ThrowsArgumentNullException**: Null arguments are rejected.
This scenario is tested by `ProblemFormatter_Write_NullArguments_ThrowsArgumentNullException`.

**ProblemFormatter_Helpers_NullText_ThrowsArgumentNullException**: A null rule id given to
`RuleHelpCommand` and null text given to `EscapeData` and `EscapeProperty` throw an
`ArgumentNullException`, instead of producing a malformed command or a `NullReferenceException`. This
scenario is tested by `ProblemFormatter_Helpers_NullText_ThrowsArgumentNullException`.

**ProblemFormatter_Write_JsonFormat_StatesFixablePerProblem**: Problems that have a fix and problems that have
none are written with `fixable` true and false. This scenario is tested by
`ProblemFormatter_Write_JsonFormat_StatesFixablePerProblem`.

The `unsafeFixable` field, its count in the summary, and the line after the summary of the standard format that names
`--unsafe-fixes` are verified through the fix command, in `FixCommandTests.cs` (see *FixCommand*), because the formatter
reads them from the problems that a fix run reports.

**ProblemFormatter_Write_JsonFormatWithoutFixResult_HasNoFixObject**: The JSON report of a lint run has no `fix`
object. This scenario is tested by `ProblemFormatter_Write_JsonFormatWithoutFixResult_HasNoFixObject`.

**ProblemFormatter_Write_JsonFormatWithFixResult_WritesFixObjectWithChangedAndRefusedFiles**: A fix result with a
changed file and a file with a refused fix is written as the `fix` object: `dryRun` false, the counts, only the two
files, for the changed file its `changed`, `written`, `applied`, `passes`, and `reachedPassLimit` and no diff, and
for the other file the refused fix with rule, line, column, message, and reason. This scenario is tested by
`ProblemFormatter_Write_JsonFormatWithFixResult_WritesFixObjectWithChangedAndRefusedFiles`.

**ProblemFormatter_Write_JsonFormatWithDryRunFixResult_WritesDiffOfChangedFiles**: For a dry run, `dryRun` is true,
`written` is false, and the unified diff of the file is in `diff`, escaped as JSON. This scenario is tested by
`ProblemFormatter_Write_JsonFormatWithDryRunFixResult_WritesDiffOfChangedFiles`.

**ProblemFormatter_Write_TextFormatWithFixResult_PrintsSameAsWithout**: The standard, parsable, and GitHub formats
print the same text with and without a fix result. This scenario is tested by
`ProblemFormatter_Write_TextFormatWithFixResult_PrintsSameAsWithout`.
