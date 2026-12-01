### SourceReader

![Linting Structure](LintingView.svg)

#### Purpose

`SourceReader` turns the bytes of a file into the text that is linted. It decides the encoding, removes the byte
order mark, and reports bytes that are not valid text instead of replacing them.

#### Data Model

The unit has no state: a table of the byte order marks that it knows, and the strict UTF-8 encoding for a file that
has none.

#### Key Methods

**TryDecode(bytes, text, error)**: Decodes a file.

- *Parameters*: the bytes; the decoded text (output); the message that tells why decoding failed (output).
- *Returns*: `true` when the bytes were decoded.
- *Preconditions*: `bytes` is not `null`.
- *Postconditions*: on success the text has no byte order mark and keeps its line endings exactly; on failure the
  text is empty and the error names the encoding.

Algorithm: compare the start of the bytes with the byte order marks, longest first (UTF-32 little endian, which
starts like UTF-16 little endian, is tried before it): UTF-32 in either byte order, UTF-8, and UTF-16 in either
byte order. The match selects the encoding and the number of bytes to skip; without a match the encoding is UTF-8.
All encodings reject invalid bytes with an exception instead of substituting a replacement character. Decode the
bytes after the mark. If the text still starts with a byte order mark character (a doubled mark), remove it; this
holds for every supported encoding. Invalid bytes include a lone surrogate or an odd number of bytes in UTF-16, and
a value above the last code point or an incomplete value in UTF-32. The name in the message is the web name of the
encoding in upper case: `UTF-8`, `UTF-16`, `UTF-16BE`, `UTF-32`, or `UTF-32BE`.

**Encode(text, original)**: Encodes a text for writing a file back.

- *Parameters*: the text to encode, and the bytes that the text was decoded from.
- *Returns*: the bytes of the text in the encoding of the original, behind the same byte order mark.
- *Preconditions*: neither argument is `null`.
- *Postconditions*: decoding the result gives the text again; the result starts with the byte order mark of the original
  when it had one.

Algorithm: detect the encoding of the original bytes with the same table as `TryDecode`; the result is the bytes of the
mark that was found (none for an original without a mark, which is UTF-8, and for an empty original) followed by the
text encoded with that encoding. A doubled mark in the original is written once, because decoding removed both. An
original with invalid bytes and no mark is encoded as UTF-8.

#### Error Handling

A `null` array throws `ArgumentNullException`, also for `Encode`, which has no other failure mode. Invalid bytes are
reported as `false` with the message
`the file is not valid <encoding> text`. Nothing else is thrown.

#### Dependencies

- **.NET BCL** — `System.Text` encodings with exception fallbacks.

#### Callers

- **YamlLinter** — decodes each file that `LintFilesAsync` reads.
- **YamlFixer** (fixing subsystem) — decodes each file that it fixes and encodes the fixed text with `Encode`.
