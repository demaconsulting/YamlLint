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
- Invalid UTF-8, a truncated UTF-16 text, and invalid bytes behind the marks of UTF-16 and UTF-32 in both byte orders
  (a lone surrogate, a value above the last code point, an incomplete value) are reported with a message that names
  the encoding and with an empty text.
- The empty file gives the empty text; a doubled mark is removed completely for every encoding; the UTF-32 little
  endian mark alone gives the empty text, not a null character; a `null` array is rejected.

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

**SourceReader_TryDecode_InvalidBytesBehindMark_ReportsErrorNamingEncoding**: For UTF-8, UTF-16 in both byte orders,
and UTF-32 in both byte orders, bytes that the encoding rejects (a lone continuation byte, a lone surrogate, an odd
number of bytes, a value above the last code point, an incomplete value) make decoding fail with an empty text and
a message that names the encoding. This scenario is tested by
`SourceReader_TryDecode_InvalidBytesBehindMark_ReportsErrorNamingEncoding`.

**SourceReader_TryDecode_DoubledMark_RemovesBothMarks**: For each of the five marked encodings, two marks before the
text are both removed. This scenario is tested by `SourceReader_TryDecode_DoubledMark_RemovesBothMarks`.

**SourceReader_TryDecode_Utf32LittleEndianMarkOnly_IsEmptyText**: The four bytes of the UTF-32 little endian mark,
which start like the UTF-16 little endian mark, give the empty text. This scenario is tested by
`SourceReader_TryDecode_Utf32LittleEndianMarkOnly_IsEmptyText`.

**SourceReader_TryDecode_EmptyBytes_ReturnsEmptyText**: No bytes decode to the empty text. This scenario is tested by
`SourceReader_TryDecode_EmptyBytes_ReturnsEmptyText`.

**SourceReader_TryDecode_DoubledUtf8Mark_RemovesBoth**: Two UTF-8 marks before the text are both removed. This
scenario is tested by `SourceReader_TryDecode_DoubledUtf8Mark_RemovesBoth`.

**SourceReader_TryDecode_NullBytes_ThrowsArgumentNullException**: A `null` array is rejected. This scenario is tested
by `SourceReader_TryDecode_NullBytes_ThrowsArgumentNullException`.

**SourceReader_TryEncode_OriginalUtf8WithoutMark_EncodesUtf8WithoutMark**: A text is encoded as UTF-8 without a mark
when the original had none, also when the original held invalid bytes, and in the encoding with the mark of the original
when it had one. This scenario is tested by `SourceReader_TryEncode_OriginalUtf8WithoutMark_EncodesUtf8WithoutMark`,
`SourceReader_TryEncode_OriginalWithByteOrderMark_KeepsEncodingAndMark`, and
`SourceReader_TryEncode_OriginalWithInvalidBytesAndNoMark_EncodesUtf8`.

**SourceReader_TryEncode_EmptyOriginal_EncodesUtf8WithoutMark**: The empty original gives UTF-8 without a mark, and the
empty text keeps only the mark of the original. This scenario is tested by
`SourceReader_TryEncode_EmptyOriginal_EncodesUtf8WithoutMark` and `SourceReader_TryEncode_EmptyText_KeepsOnlyTheMark`.

**SourceReader_TryEncode_OriginalWithDoubledMark_WritesOneMark**: An original with a doubled mark gets one mark. This
scenario is tested by `SourceReader_TryEncode_OriginalWithDoubledMark_WritesOneMark`.

**SourceReader_TryEncode_UnpairedSurrogate_ReportsErrorNamingEncoding**: A text with a lone high or low surrogate gives
`false`, no bytes, and the message `the text cannot be encoded as <encoding>` for every encoding, and does not throw;
a valid pair of surrogates is encoded. This scenario is tested by
`SourceReader_TryEncode_UnpairedSurrogate_ReportsErrorNamingEncoding` and
`SourceReader_TryEncode_SurrogatePair_Succeeds`.

**SourceReader_TryEncode_NullArguments_ThrowArgumentNullException**: Null arguments are rejected. This scenario is
tested by `SourceReader_TryEncode_NullArguments_ThrowArgumentNullException`.
