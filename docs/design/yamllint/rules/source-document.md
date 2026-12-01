### SourceDocument

![Rules Structure](RulesView.svg)

#### Purpose

`SourceDocument` presents the text of a document to the line-based rules as numbered lines, each with its text,
its terminator, and its length in characters. It exists so that every line-based rule agrees on what a line is
and none of them has to split text itself. Later token-based rules extend it with further views; the line view
and the rules that use it stay unchanged.

#### Data Model

- `SourceDocument` (internal sealed immutable class): the `Text` it was created from and the ordered `Lines`,
  exposed as a read-only wrapper over the list that `Create` builds, so that a rule cannot change the document
  that the other rules see by casting `Lines` back to a list.
- `SourceLine` (internal sealed immutable class): the 1-based `Number`; the `Text` without terminator; the
  `Terminator` (`"\n"`, `"\r\n"`, or the empty string for a last line that has none); and the `Length` of the text
  in Unicode code points.

Invariants: line numbers are consecutive from 1; the concatenation of text and terminator of all lines equals the
original text; the empty text has no lines; only the last line can have an empty terminator.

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

#### Error Handling

A `null` text, or a `null` line text or terminator, throws `ArgumentNullException`. There is no other failure
mode: every string is a valid document.

#### Dependencies

- **.NET BCL** — `string` and `char` surrogate tests. The unit depends on no other unit.

#### Callers

- **RuleCatalog** — `ILintRule.Check` receives a `SourceDocument`.
- Each rule unit — reads `Lines`, `Text`, and `Terminator` to find violations.
- **DocumentLinter** (linting subsystem) — creates the document from the file text.
