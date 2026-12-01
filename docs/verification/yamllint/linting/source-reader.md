### SourceReader

#### Verification Approach

`SourceReader` is verified with unit tests in `SourceReaderTests.cs`. The unit works on byte arrays and never
touches the file system, so the tests build the bytes in memory, with the preamble and the encoding of each
supported encoding, and decode them; nothing is mocked.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- UTF-8 without a mark, with non-ASCII characters and a character outside the basic plane, is decoded unchanged.
- The marks of UTF-8, UTF-16 in both byte orders, and UTF-32 in both byte orders select the encoding, are removed,
  and leave carriage return and line feed endings alone.
- Invalid UTF-8 and a truncated UTF-16 text are reported with a message that names the encoding.
- The empty file gives the empty text; a doubled mark is removed completely; a `null` array is rejected.

#### Test Scenarios

**SourceReader_TryDecode_Utf8WithoutMark_DecodesText**: UTF-8 bytes without a mark are decoded to the same text.
This scenario is tested by `SourceReader_TryDecode_Utf8WithoutMark_DecodesText`.

**SourceReader_TryDecode_ByteOrderMark_SelectsEncodingAndRemovesMark**: For each of the five marked encodings, the
text behind the mark is decoded without the mark and with its line endings. This scenario is tested by
`SourceReader_TryDecode_ByteOrderMark_SelectsEncodingAndRemovesMark`.

**SourceReader_TryDecode_InvalidUtf8_ReportsError**: A lone continuation byte makes decoding fail with an error that
names UTF-8 and an empty text. This scenario is tested by `SourceReader_TryDecode_InvalidUtf8_ReportsError`.

**SourceReader_TryDecode_TruncatedUtf16_ReportsError**: A UTF-16 mark followed by one byte makes decoding fail with
an error that names UTF-16. This scenario is tested by `SourceReader_TryDecode_TruncatedUtf16_ReportsError`.

**SourceReader_TryDecode_EmptyBytes_ReturnsEmptyText**: No bytes decode to the empty text. This scenario is tested by
`SourceReader_TryDecode_EmptyBytes_ReturnsEmptyText`.

**SourceReader_TryDecode_DoubledUtf8Mark_RemovesBoth**: Two UTF-8 marks before the text are both removed. This
scenario is tested by `SourceReader_TryDecode_DoubledUtf8Mark_RemovesBoth`.

**SourceReader_TryDecode_NullBytes_ThrowsArgumentNullException**: A `null` array is rejected. This scenario is tested
by `SourceReader_TryDecode_NullBytes_ThrowsArgumentNullException`.
