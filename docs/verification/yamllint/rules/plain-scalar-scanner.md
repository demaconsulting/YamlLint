### PlainScalarScanner

#### Verification Approach

`PlainScalarScanner` is verified with unit tests in `PlainScalarScannerTests.cs`, which also cover the types
`PlainScalar`, `ValueEdit`, and `ValueFinding` that the unit defines. The unit depends on `SourceDocument` (with its
token view), which is real in the tests, so no mocking is used. The tests build documents with the `Yaml` helper, scan
them, and assert on the text, the extent, and the flags of the scalars. The behavior that the flags stand for (a tag
before a scalar, a key indicator, and the version directive) follows the token before the scalar in yamllint 1.38, which
was compared with the rules that use the scanner on the same texts and on the YAML files of the repository.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- Plain scalars are returned in document order with their text as written and their exact extent, a scalar of
  several lines has a line break in its text, and the colon before a closing brace or bracket is not part of a key.
- Quoted and block scalars are not returned.
- A tag before a scalar is told, whether it stands before or after an anchor; an anchor alone is not a tag.
- A key indicator directly before a scalar is told.
- A version directive for YAML 1.2 marks the scalars of the stream until a document end marker, and not past a document
  start marker; other versions and other directives do not mark.
- Line feed and carriage return line feed endings give the same text and positions.
- A text without scalars gives none, a syntax error gives only the scalars that were settled, the result is read-only,
  and a `null` document is rejected.
- An edit and a finding with an edit compare by value.

#### Test Scenarios

**PlainScalarScanner_Scan_PlainScalars_ReturnsTextAndExtent**: Scalars of a block mapping and a flow sequence are
returned in order with their text and where they start and end. This scenario is tested by
`PlainScalarScanner_Scan_PlainScalars_ReturnsTextAndExtent`.

**PlainScalarScanner_Scan_MultiLineScalar_TextHasLineBreak**: A plain scalar that continues on the next line is one
scalar whose text has a line break. This scenario is tested by
`PlainScalarScanner_Scan_MultiLineScalar_TextHasLineBreak`.

**PlainScalarScanner_Scan_KeyBeforeClosingBracket_ExcludesColon**: A key whose colon stands directly before the closing
brace or bracket of a flow collection is returned without the colon and with an extent that ends before it, while a
scalar that merely contains a colon is not changed. This scenario is tested by
`PlainScalarScanner_Scan_KeyBeforeClosingBracket_ExcludesColon`.

**PlainScalarScanner_Scan_QuotedAndBlockScalars_AreNotReturned**: Single quoted, double quoted, literal, and folded
scalars are not returned. This scenario is tested by `PlainScalarScanner_Scan_QuotedAndBlockScalars_AreNotReturned`.

**PlainScalarScanner_Scan_TagBeforeScalar_SetsFollowsTag**: A scalar after a tag or the non-specific tag is marked, and
one after an anchor alone is not, while one after an anchor and a tag, in either order, is. This scenario is tested by
`PlainScalarScanner_Scan_TagBeforeScalar_SetsFollowsTag`.

**PlainScalarScanner_Scan_KeyIndicator_SetsIsKey**: Simple keys of block and flow mappings and explicit keys are marked,
values are not, and a key after an anchor is not. This scenario is tested by
`PlainScalarScanner_Scan_KeyIndicator_SetsIsKey`.

**PlainScalarScanner_Scan_VersionDirective_SetsIsYaml12UntilDocumentEnd**: The version directive for YAML 1.2 marks the
scalars of its document and of the next document of the stream, the mark ends at the end marker, and a directive for
YAML 1.1 or a tag directive does not mark. This scenario is tested by
`PlainScalarScanner_Scan_VersionDirective_SetsIsYaml12UntilDocumentEnd`.

**PlainScalarScanner_Scan_CrlfAndLf_GiveSamePositions**: Carriage return line feed endings give the same scalars and
positions as line feed endings. This scenario is tested by `PlainScalarScanner_Scan_CrlfAndLf_GiveSamePositions`.

**PlainScalarScanner_Scan_NoScalars_ReturnsEmpty**: The empty text, a comment, empty markers, and an empty flow
sequence give no scalar. This scenario is tested by `PlainScalarScanner_Scan_NoScalars_ReturnsEmpty`.

**PlainScalarScanner_Scan_SyntaxError_ReturnsOnlySettledScalars**: The scalars before an unclosed quote are returned,
and a text that fails at its start gives none, without an exception. This scenario is tested by
`PlainScalarScanner_Scan_SyntaxError_ReturnsOnlySettledScalars`.

**PlainScalarScanner_Scan_Result_IsReadOnly**: The returned list refuses changes when cast to `IList`. This scenario is
tested by `PlainScalarScanner_Scan_Result_IsReadOnly`.

**PlainScalarScanner_Scan_NullDocument_ThrowsArgumentNullException**: A `null` document is rejected and the exception
names the parameter. This scenario is tested by `PlainScalarScanner_Scan_NullDocument_ThrowsArgumentNullException`.

**ValueEdit_Equality_ComparesSpanAndReplacement**: Edits with the same span and replacement are equal, one with another
replacement is not, and findings compare by their finding and edit. This scenario is tested by
`ValueEdit_Equality_ComparesSpanAndReplacement`.
