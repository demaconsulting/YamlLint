### SourceDocument

![Rules Structure](RulesView.svg)

#### Purpose

`SourceDocument` presents the text of a document to the rules: as numbered lines, each with its text, its terminator,
and its length in characters, for the line-based rules, and as the token view `Tokens`, for the token-based rules. It
exists so that every rule agrees on what a line is and where a character of the text is, and none of them has to split
text or compute positions itself. The line view and the rules that use it do not depend on the token view.

#### Data Model

- `SourceDocument` (internal sealed immutable class): the `Text` it was created from and the ordered `Lines`,
  exposed as a read-only wrapper over the list that `Create` builds, so that a rule cannot change the document
  that the other rules see by casting `Lines` back to a list. `Tokens` is the `TokenStream` of the text, created on
  the first request with a `Lazy` value that is safe for several threads, so the line-based rules never read the
  tokens and every caller gets the same instance.
- `SourceLine` (internal sealed immutable class): the 1-based `Number`; the `StartIndex`, the 0-based UTF-16 offset
  of the first character of the line in the text; the `Text` without terminator; the `Terminator` (`"\n"`, `"\r\n"`,
  or the empty string for a last line that has none); and the `Length` of the text in Unicode code points.

Invariants: line numbers are consecutive from 1; the concatenation of text and terminator of all lines equals the
original text; the empty text has no lines; only the last line can have an empty terminator; and the `StartIndex`
of each line is the sum of the lengths of the text and terminator of the lines before it.

#### Key Methods

**SourceDocument.Create(text)**: Builds the line view.

- *Parameters*: `string text` — the document text with any byte order mark already removed.
- *Returns*: `SourceDocument`.
- *Preconditions*: `text` is not `null`.
- *Postconditions*: Lines are numbered from 1 and together reproduce the text.

Algorithm: walk the text one line feed at a time. A line ends at a line feed; when the character before the line
feed is a carriage return, that carriage return belongs to the terminator (`"\r\n"`), otherwise the terminator
is `"\n"`. A lone carriage return stays in the line text. The text after the last line feed forms a final line
only when it is not empty, with an empty terminator; so text ending with a line feed has no extra empty line and
the empty text has none at all. No newline normalization is applied.

**SourceLine.Length**: Computed once when the line is created. It counts code points: every UTF-16 unit counts
as one, except a low surrogate that directly follows a high surrogate, which completes a pair and adds nothing.
An unpaired surrogate counts as one.

**SourceLine.ColumnOf(index)**: Converts a 0-based UTF-16 index into the line text to the 1-based column that rules
report, counted in code points like `Length`. A line whose length in code points equals the length of its text has
no surrogate pairs, so the column is the index plus one; otherwise the code points before the index are counted. The
index may equal the length of the text, which gives the column just after the last character. An index outside that
range throws `ArgumentOutOfRangeException`.

**SourceDocument.GetPosition(index)**: Converts a 0-based UTF-16 offset into the text to a `SourcePosition` with the
line and the column that rules report.

- *Parameters*: `int index` - an offset from 0 to the length of the text, inclusive.
- *Returns*: `SourcePosition` that holds the offset, the 1-based line, and the 1-based column in code points.
- *Preconditions*: `index` is inside the text or at its end.
- *Postconditions*: positions are consistent with the line view.

Algorithm: the empty text has no line, so its position is line 1, column 1. The end of text that ends with a line
break is the start of a line that the line view does not have: line number of the last line plus one, column 1.
Otherwise a binary search over the `StartIndex` of the lines finds the last line that starts at or before the offset,
and `SourceLine.ColumnOf` converts the offset inside the line to a column. An offset inside a terminator (the carriage
return or the line feed) is clamped to the end of the line text, so its column is just after the last character. An
offset outside the text throws `ArgumentOutOfRangeException`.

#### Error Handling

A `null` text, or a `null` line text or terminator, throws `ArgumentNullException`. An offset outside the text given to
`GetPosition`, or an index outside the line given to `ColumnOf`, throws `ArgumentOutOfRangeException`. There is no
other failure mode: every string is a valid document, and the token view does not throw for text that is not
well-formed YAML.

#### Dependencies

- **.NET BCL** — `string`, `char` surrogate tests, and `Lazy<T>`.
- **TokenStream** — the token view that `Tokens` creates on first use.

#### Callers

- **RuleCatalog** — `ILintRule.Check` receives a `SourceDocument`.
- Each rule unit — reads `Lines`, `Text`, and `Terminator` to find violations, and the token-based rules read `Tokens`
  and `GetPosition`.
- **TokenStream** — reads `Text` and uses `GetPosition` to compute the positions of tokens and comments.
- **DocumentLinter** (linting subsystem) — creates the document from the file text.
