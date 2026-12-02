### PyYamlStrictness

#### Verification Approach

`PyYamlStrictness` is verified with unit tests in `PyYamlStrictnessTests.cs`. The unit reads a `SourceDocument` with its
token view, which is real in the tests, so nothing is mocked. The tests build texts, read the failure of the scanner
from the token view (which applies it) and the failure of the parser from `FindParserFailure`, and assert on the 1-based
line and column and on the reason. The expected positions and reasons are those that PyYAML 6 gives for the same texts
(the problem text and the mark of its error): they were taken from PyYAML and compared again with the library on the
files of the verification corpus (the yaml-test-suite, the examples of the YAML 1.2 specification, and real-world files)
and on about twenty thousand texts that were generated from those files by inserting tabs, colons, question marks,
document markers, anchors, and tags. In that comparison no text that PyYAML accepts was reported.

Some texts are rejected by the YAML reader itself (for example a percent sign that starts a plain scalar in a block
mapping, or a `%YAML` directive without a number), so the tests use only texts that the reader accepts and that the unit
alone must report; the other texts are checked through the syntax check.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- A tab after a flow sequence, a value, a colon, a hyphen, or a document start marker, inside a plain scalar, and in the
  indentation of a plain scalar is a scanner failure at the tab; a tab inside a quoted scalar, the content of a block
  scalar, a comment, or a skipped directive is not. A tab in the header of a block scalar and one that starts the
  content of a top-level block scalar are failures with the reasons of PyYAML. Columns count code points.
- An anchor or alias name with a character other than a letter, a digit, a hyphen, or an underscore, and an empty name,
  are failures at the character; a good name is not.
- A `%YAML` directive that PyYAML does not read, and a directive name followed by a tab, are failures at the character
  where PyYAML stops; a good directive is not.
- A plain scalar of a flow collection that starts with a percent sign or an at sign is a failure; one of these
  characters inside a scalar is not.
- A top-level block scalar whose content starts in column 1 is a failure at the first line that PyYAML does not take;
  one with indented content, an indentation indicator, or a document marker is not.
- Content after a document end marker, a document end marker as the first token, and content after a directive without a
  document start marker are failures with the reasons of PyYAML; documents with their markers are not.
- A colon without a key in a block mapping, a colon in a flow collection that has no key on its line, that starts an
  entry, or that follows a colon, a question mark inside a plain scalar or after a colon in a flow collection, a second
  node in one entry, a tag that ends with a comma before a tag or a key on another line, and a second key on the line of
  an anchor whose name ends with a colon are failures with the reasons of PyYAML.
- Explicit keys, empty explicit keys, keys without a value, flow collections with keys, explicit keys, anchors, and
  tags, and the empty collections are not failures.
- A scanner failure stops the token view: no token starts at or after it.
- A `null` document, token list, or comment list is rejected.

#### Test Scenarios

**PyYamlStrictness_FindScannerFailure_TabOutsideTokens_ReportsTheTab**: Tabs after a flow sequence, a value, a colon, a
hyphen, a question mark, a document start marker, a quoted scalar, and a comma, and inside a plain scalar and the
indentation of one, are reported at the tab with the reason `found character '\t' that cannot start any token`. This
scenario is tested by `PyYamlStrictness_FindScannerFailure_TabOutsideTokens_ReportsTheTab`.

**PyYamlStrictness_FindScannerFailure_TabInsideTokens_ReportsNothing**: A tab inside a double-quoted and a single-quoted
scalar, the content of a block scalar, a comment, a quoted scalar that continues on the next line, and a directive that
PyYAML skips is not a failure. This scenario is tested by
`PyYamlStrictness_FindScannerFailure_TabInsideTokens_ReportsNothing`.

**PyYamlStrictness_FindScannerFailure_TabInBlockScalar_ReportsTheReasonOfPyYaml**: A tab after the indicators of a block
scalar header, one after an indentation indicator, and one that starts the content of a top-level block scalar are
reported with the reasons of PyYAML. This scenario is tested by
`PyYamlStrictness_FindScannerFailure_TabInBlockScalar_ReportsTheReasonOfPyYaml`.

**PyYamlStrictness_FindScannerFailure_Failure_StopsTheTokenStream**: A mapping with a tab after the colon of its second
entry has the failure at the tab, no token that starts at or after it, and the tokens before it. This scenario is tested
by `PyYamlStrictness_FindScannerFailure_Failure_StopsTheTokenStream`.

**PyYamlStrictness_FindScannerFailure_AnchorName_ReportsTheCharacter**: Anchor and alias names with a letter outside
ASCII, a period, and a leading colon are reported at that character with the reason of PyYAML. This scenario is tested
by `PyYamlStrictness_FindScannerFailure_AnchorName_ReportsTheCharacter`.

**PyYamlStrictness_FindScannerFailure_Directive_ReportsTheReasonOfPyYaml**: A `%YAML` directive with a number that is
followed by a number sign, one whose word is followed by a tab, and an unknown directive whose name is followed by a tab
are reported where PyYAML stops. This scenario is tested by
`PyYamlStrictness_FindScannerFailure_Directive_ReportsTheReasonOfPyYaml`.

**PyYamlStrictness_FindScannerFailure_ReservedCharacterStartsScalar_ReportsTheCharacter**: A plain scalar of a flow
collection that starts with a percent sign or an at sign is reported at the character. This scenario is tested by
`PyYamlStrictness_FindScannerFailure_ReservedCharacterStartsScalar_ReportsTheCharacter`.

**PyYamlStrictness_FindScannerFailure_ReservedCharacterInside_ReportsNothing**: A percent sign or an at sign inside a
scalar, and the percent sign of a good directive, are not failures. This scenario is tested by
`PyYamlStrictness_FindScannerFailure_ReservedCharacterInside_ReportsNothing`.

**PyYamlStrictness_FindScannerFailure_TopLevelBlockScalarLooksLikeDirective_ReportsTheName**: The content line `%!PS` of
a top-level literal scalar is read as a directive with a bad name and is reported at the exclamation mark. This scenario
is tested by `PyYamlStrictness_FindScannerFailure_TopLevelBlockScalarLooksLikeDirective_ReportsTheName`.

**PyYamlStrictness_FindScannerFailure_AfterSupplementaryCharacter_CountsCodePoints**: The column of a tab after a
character outside the Basic Multilingual Plane counts that character once, and the empty text has no failure. This
scenario is tested by `PyYamlStrictness_FindScannerFailure_AfterSupplementaryCharacter_CountsCodePoints`.

**PyYamlStrictness_FindParserFailure_TopLevelBlockScalarNotIndented_ReportsTheFirstLine**: Folded and literal scalars at
the top level with content in column 1, with a comment before the content, and with blank lines before it are reported
at the first line that PyYAML does not take. This scenario is tested by
`PyYamlStrictness_FindParserFailure_TopLevelBlockScalarNotIndented_ReportsTheFirstLine`.

**PyYamlStrictness_FindParserFailure_TopLevelBlockScalarAccepted_ReportsNothing**: Indented top-level scalars, one
followed by a document marker, and a nested scalar are not failures. This scenario is tested by
`PyYamlStrictness_FindParserFailure_TopLevelBlockScalarAccepted_ReportsNothing`.

**PyYamlStrictness_FindParserFailure_DocumentMarkerOutOfPlace_ReportsTheMarkerOrContent**: A bare document after `...`
(the case of the bug report), a document end marker as the first token, and content or the end of the stream after a
directive are reported with the reasons of PyYAML at the content or the end. This scenario is tested by
`PyYamlStrictness_FindParserFailure_DocumentMarkerOutOfPlace_ReportsTheMarkerOrContent`.

**PyYamlStrictness_FindParserFailure_DocumentMarkersAccepted_ReportsNothing**: Documents with their markers, repeated
end markers, and good `%YAML` directives are not failures. This scenario is tested by
`PyYamlStrictness_FindParserFailure_DocumentMarkersAccepted_ReportsNothing`.

**PyYamlStrictness_FindParserFailure_BlockColonWithoutKey_ReportsTheColon**: A colon without a key at the start of a
mapping, in a nested mapping, after a hyphen, after a question mark, and after a complete entry is reported at the
colon. This scenario is tested by `PyYamlStrictness_FindParserFailure_BlockColonWithoutKey_ReportsTheColon`.

**PyYamlStrictness_FindParserFailure_BlockKeysAccepted_ReportsNothing**: Explicit keys, an empty explicit key, a key
without a value, and collections as explicit keys are not failures. This scenario is tested by
`PyYamlStrictness_FindParserFailure_BlockKeysAccepted_ReportsNothing`.

**PyYamlStrictness_FindParserFailure_FlowColonWithoutKey_ReportsTheColon**: Colons in flow collections on another line
than the key, at the start of an entry, after a comma, after a colon, and as the first character of a scalar are
reported at the colon with the reason that fits the place. This scenario is tested by
`PyYamlStrictness_FindParserFailure_FlowColonWithoutKey_ReportsTheColon`.

**PyYamlStrictness_FindParserFailure_FlowQuestionMark_ReportsTheQuestionMark**: A question mark inside a plain scalar of
a flow sequence and a flow mapping, and one after a colon, are reported at the question mark. This scenario is tested by
`PyYamlStrictness_FindParserFailure_FlowQuestionMark_ReportsTheQuestionMark`.

**PyYamlStrictness_FindParserFailure_FlowEntryNodes_ReportsTheSecondNode**: A flow entry with a collection and then a
scalar, a tag that ends with a comma before a key on the next line, and a tag that ends with a comma before a second tag
are reported at the place that PyYAML names. This scenario is tested by
`PyYamlStrictness_FindParserFailure_FlowEntryNodes_ReportsTheSecondNode`.

**PyYamlStrictness_FindParserFailure_AnchorEndsWithColon_ReportsTheSecondKey**: A second key on the line of an anchor
whose name ends with a colon is reported at its colon, in a sequence entry and at the start of a document. This scenario
is tested by `PyYamlStrictness_FindParserFailure_AnchorEndsWithColon_ReportsTheSecondKey`.

**PyYamlStrictness_FindParserFailure_FlowCollectionsAccepted_ReportsNothing**: About thirty-five texts with flow
collections, explicit keys, anchors, tags, and empty collections that PyYAML reads are not failures. This scenario is
tested by `PyYamlStrictness_FindParserFailure_FlowCollectionsAccepted_ReportsNothing`.

**PyYamlStrictness_FindFailure_NullArguments_ThrowArgumentNullException**: A `null` document, token list, or comment
list is rejected. This scenario is tested by `PyYamlStrictness_FindFailure_NullArguments_ThrowArgumentNullException`.
