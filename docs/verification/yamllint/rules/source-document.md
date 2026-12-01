### SourceDocument

#### Verification Approach

`SourceDocument` is verified with unit tests in `SourceDocumentTests.cs`. The unit depends only on the .NET base
class library, so no mocking is required. The tests build documents with the `Yaml` test helper, which makes
line endings, trailing spaces, and a missing final line feed explicit in the test code, and assert on the lines,
their text, terminators, and lengths.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- Lines are numbered from 1; the empty text has no lines; text that ends with a line feed has no extra line; a
  last line without a terminator is a line with an empty terminator.
- Line feed and carriage return plus line feed are terminators; a lone carriage return stays in the text.
- The length counts code points, with a surrogate pair counted once and an unpaired surrogate counted as one.
- The column of a position counts code points, may point just after the last character, and rejects an index
  outside the line.

#### Test Scenarios

**SourceDocument_Create_EmptyText_HasNoLines**: The empty text has no lines and keeps its text. This scenario is
tested by `SourceDocument_Create_EmptyText_HasNoLines`.

**SourceDocument_Create_LfAndCrlf_SplitsWithTerminators**: Lines ending with a line feed and with a carriage
return plus line feed are split with their terminators and numbers. This scenario is tested by
`SourceDocument_Create_LfAndCrlf_SplitsWithTerminators`.

**SourceDocument_Create_LoneCarriageReturn_StaysInLine**: A carriage return in the middle of a line, and one at the
end of a last line without a line feed, stay in the text of their lines. This scenario is tested by
`SourceDocument_Create_LoneCarriageReturn_StaysInLine`.

**SourceDocument_Create_NoFinalNewline_LastLineHasEmptyTerminator**: A document without a final line feed has its
last line with an empty terminator. This scenario is tested by
`SourceDocument_Create_NoFinalNewline_LastLineHasEmptyTerminator`.

**SourceDocument_Create_TrailingNewline_NoExtraLine**: A document that ends with a line feed has no extra empty
line. This scenario is tested by `SourceDocument_Create_TrailingNewline_NoExtraLine`.

**SourceDocument_Create_BlankLines_AreEmptyLines**: Blank lines with each terminator kind are lines with empty
text. This scenario is tested by `SourceDocument_Create_BlankLines_AreEmptyLines`.

**SourceDocument_Create_NullText_ThrowsArgumentNullException**: A `null` text is rejected. This scenario is tested
by `SourceDocument_Create_NullText_ThrowsArgumentNullException`.

**SourceLine_Length_AstralCharacter_CountsCodePoints**: A surrogate pair counts once. This scenario is tested by
`SourceLine_Length_AstralCharacter_CountsCodePoints`.

**SourceDocument_Lines_CastToMutableCollection_CannotChangeDocument**: The lines of a document are not a `List`,
are read-only when cast to `IList<SourceLine>`, reject writes, and leave the document unchanged. This scenario is
tested by `SourceDocument_Lines_CastToMutableCollection_CannotChangeDocument`.

**SourceLine_Length_UnpairedSurrogate_CountsAsOne**: Unpaired surrogates count once each. This scenario is tested
by `SourceLine_Length_UnpairedSurrogate_CountsAsOne`.

**SourceLine_Constructor_NullArguments_ThrowsArgumentNullException**: A `null` text or terminator is rejected.
This scenario is tested by `SourceLine_Constructor_NullArguments_ThrowsArgumentNullException`.

**SourceLine_ColumnOf_AstralCharacter_CountsCodePointsBeforeIndex**: Columns count a surrogate pair once, and the end
of the line is allowed. This scenario is tested by `SourceLine_ColumnOf_AstralCharacter_CountsCodePointsBeforeIndex`.

**SourceLine_ColumnOf_PlainText_IsIndexPlusOne**: Without surrogate pairs the column is the index plus one. This
scenario is tested by `SourceLine_ColumnOf_PlainText_IsIndexPlusOne`.

**SourceLine_ColumnOf_IndexOutOfRange_ThrowsArgumentOutOfRangeException**: A negative index or one beyond the end
is rejected. This scenario is tested by `SourceLine_ColumnOf_IndexOutOfRange_ThrowsArgumentOutOfRangeException`.
