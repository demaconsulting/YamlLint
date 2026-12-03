### SyntaxChecker

#### Verification Approach

`SyntaxChecker` is verified with unit tests in `SyntaxCheckerTests.cs` that give it small YAML texts, built with the
`Yaml` test helper, and check the finding that it returns. The real YamlDotNet parser is used; nothing is mocked. The
positions that the tests pin (line 3, column 2 for a bad indentation; line 2, column 1 for an unclosed flow
sequence) are the positions that the OTS integration tests pin for the parser, so a change of the library fails both.
The position of a tab-indentation error is coarse, so that test checks only that it is on one of the lines of the
text.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- Well-formed YAML (empty, comments only, several documents, flow collections, block scalars with `#`) gives no
  finding, and so do duplicate keys, an undefined alias, and a tab inside a quoted scalar, a block scalar, or a comment.
- A text that the YAML reader accepts and that PyYAML rejects (a tab after a value or a flow sequence, a bare document
  after `...`, a colon without a key, a bad anchor name or `%YAML` directive) is reported at the first failure with the
  position and the reason of PyYAML; of a failure of the scanner and one of the parser, the earlier is reported.
- A bad indentation, an unclosed double quote, an unclosed flow sequence, and a tab indentation each give a finding
  whose message starts with `syntax error: ` and has no position prefix and no line break; the first and the third
  are at the pinned positions, and the first two have the exact reason of the parser in lower case without a final
  period.
- A double-quoted scalar whose continuation line is indented no more than its key (the text of issue 16, a top-level
  case like QB6E, and a sequence entry with a mapping) is reported at the first such continuation line with the message
  `syntax error: continuation line of a quoted scalar must be indented more than its key`; the same scalar with the
  continuation lines indented more is accepted, and the fixer leaves the text unchanged.
- A failure without a position or reason gives a finding on line 1 whose message names the flow collection that was
  left open, with its line and column.
- A `null` text and a `null` document are rejected.

#### Test Scenarios

**SyntaxChecker_Check_WellFormedYaml_ReturnsNull**: Well-formed texts, including the empty text, a comment, several
documents, flow collections, a block scalar with a hash, duplicate keys, an undefined alias, a tab inside a quoted
scalar, a block scalar, or a comment, an explicit key, and a flow mapping with an entry that has no value, give no
finding. This scenario is tested by `SyntaxChecker_Check_WellFormedYaml_ReturnsNull`.

**SyntaxChecker_Check_BadIndentation_ReportsPositionAndMessage**: A mapping whose third line is indented by one space is
reported at line 3, column 2 with the message `syntax error: while parsing a block mapping, did not find expected
key`. This scenario is tested by `SyntaxChecker_Check_BadIndentation_ReportsPositionAndMessage`.

**SyntaxChecker_Check_UnclosedQuote_ReportsParserReasonInLowerCaseWithoutPeriod**: A double-quoted scalar that is never
closed is reported with the reason of the parser, in lower case, without a final period, position text, or line
break. This scenario is tested by `SyntaxChecker_Check_UnclosedQuote_ReportsParserReasonInLowerCaseWithoutPeriod`.

**SyntaxChecker_Check_UnclosedFlowSequence_ReportsPosition**: A flow sequence that is never closed is reported at line
2, column 1. This scenario is tested by `SyntaxChecker_Check_UnclosedFlowSequence_ReportsPosition`.

**SyntaxChecker_Check_TabIndentation_ReportsErrorOnTheLine**: A second line that starts with a tab is reported on
one of the lines of the text. This scenario is tested by `SyntaxChecker_Check_TabIndentation_ReportsErrorOnTheLine`.

**SyntaxChecker_Check_BugReportCases_ReportsTheSyntaxErrorOfYamllint**: A tab after a flow sequence and a bare document
after a document end marker, the two texts of the bug report that the YAML reader accepts, are reported with the
position and the reason that yamllint gives. This scenario is tested by
`SyntaxChecker_Check_BugReportCases_ReportsTheSyntaxErrorOfYamllint`.

**SyntaxChecker_Check_TextThatPyYamlRejects_ReportsTheFirstFailure**: Texts with a tab after a value, a hyphen, or an
indicator, a colon without a key, a document end marker without content, a bad anchor name, a bad `%YAML` directive,
and a plain scalar that starts with a reserved character, are reported at the first failure, with a message that starts
with `syntax error: `. This scenario is tested by `SyntaxChecker_Check_TextThatPyYamlRejects_ReportsTheFirstFailure`.

**SyntaxChecker_Check_ScannerAndParserFailure_ReportsTheEarlierOne**: A text with a colon without a key on line 1 and a
tab on line 2 is reported at the colon, and the same two the other way round at the tab. This scenario is tested by
`SyntaxChecker_Check_ScannerAndParserFailure_ReportsTheEarlierOne`.

**SyntaxChecker_Check_FailureWithoutPosition_FallsBackToLastEventAndNamesOpenFlowCollection**: A flow sequence that
makes the parser fail without a position or reason is reported on line 1 with a message that says that the flow
collection starting at line 1, column 4 is not closed. This scenario is tested by
`SyntaxChecker_Check_FailureWithoutPosition_FallsBackToLastEventAndNamesOpenFlowCollection`.

**SyntaxChecker_Check_TagRejectedByScanner_ReportsSyntaxProblem**: A tag with a handle that is not a valid URI, which
the YAML library rejects with an argument exception, is reported as a syntax problem on line 1 and does not stop the
checker. This scenario is tested by `SyntaxChecker_Check_TagRejectedByScanner_ReportsSyntaxProblem`.

**SyntaxChecker_Check_QuotedScalarNotIndentedBehindKey_ReportsActionableMessage**: Four texts with a double-quoted
scalar whose continuation line is not indented more than the block collection (issue 16, a top-level key as in QB6E,
a later line after a correctly indented one, and a sequence entry with a mapping) are reported at the offending
continuation line with the message `syntax error: continuation line of a quoted scalar must be indented more than its
key`. This scenario is tested by `SyntaxChecker_Check_QuotedScalarNotIndentedBehindKey_ReportsActionableMessage`.

**SyntaxChecker_Check_QuotedScalarIndentedBehindKey_ReturnsNull**: The text of issue 16 with the continuation line
indented one level deeper than the key gives no finding. This scenario is tested by
`SyntaxChecker_Check_QuotedScalarIndentedBehindKey_ReturnsNull`.

**FixingSubsystem_QuotedScalarNotIndentedBehindKey_IsNotModified**: The fixer returns the text of issue 16 unchanged,
with a trailing space that would otherwise be fixed, and reports the syntax problem as not fixable. This scenario is
tested by `FixingSubsystem_QuotedScalarNotIndentedBehindKey_IsNotModified`.

**SyntaxChecker_Check_NullText_ThrowsArgumentNullException**: A `null` text and a `null` document are rejected. This
scenario is tested by `SyntaxChecker_Check_NullText_ThrowsArgumentNullException`.
