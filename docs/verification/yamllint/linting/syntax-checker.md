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
  finding, and so do duplicate keys and an undefined alias.
- A bad indentation, an unclosed flow sequence, and a tab indentation each give a finding whose message starts with
  `syntax error: ` and has no position prefix and no line break; the first two are at the pinned positions.
- A failure without a position gives a finding on line 1 with the generic message.
- A `null` text is rejected.

#### Test Scenarios

**SyntaxChecker_Check_WellFormedYaml_ReturnsNull**: Eight well-formed texts, including the empty text, a comment,
several documents, flow collections, a block scalar with a hash, duplicate keys, and an undefined alias, give no
finding. This scenario is tested by `SyntaxChecker_Check_WellFormedYaml_ReturnsNull`.

**SyntaxChecker_Check_BadIndentation_ReportsPositionAndMessage**: A mapping whose third line is indented by one space is
reported at line 3, column 2. This scenario is tested by `SyntaxChecker_Check_BadIndentation_ReportsPositionAndMessage`.

**SyntaxChecker_Check_UnclosedFlowSequence_ReportsPosition**: A flow sequence that is never closed is reported at line
2, column 1. This scenario is tested by `SyntaxChecker_Check_UnclosedFlowSequence_ReportsPosition`.

**SyntaxChecker_Check_TabIndentation_ReportsErrorOnTheLine**: A second line that starts with a tab is reported on
one of the lines of the text. This scenario is tested by `SyntaxChecker_Check_TabIndentation_ReportsErrorOnTheLine`.

**SyntaxChecker_Check_FailureWithoutPosition_FallsBackToLastEventAndGenericMessage**: A flow sequence that makes the
parser fail without a position is reported on line 1 with the generic message. This scenario is tested by
`SyntaxChecker_Check_FailureWithoutPosition_FallsBackToLastEventAndGenericMessage`.

**SyntaxChecker_Check_NullText_ThrowsArgumentNullException**: A `null` text is rejected. This scenario is tested by
`SyntaxChecker_Check_NullText_ThrowsArgumentNullException`.
