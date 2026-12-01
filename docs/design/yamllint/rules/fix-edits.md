### FixEdits

![Rules Structure](RulesView.svg)

#### Purpose

`FixEdits` holds the edit building blocks that more than one fixable rule needs: removing a document marker, moving the
lines of a block to the left when the indicator in front of it loses spaces, and finding the lines that are the content
of a block scalar, where every character is data.

#### Data Model

- `FixEdits` (internal static class): no state; every method returns edits against the text of the document it is given.
- `BlockScalarContent` (internal static class): no state; the line numbers of the content of the block scalars of a
  document, and the scalar token that a line belongs to.

#### Key Methods

**RemoveMarker(document, marker)**: The edit that removes a document marker (`---` or `...`). A marker that is alone on
its line removes the whole line with its terminator; a marker with content or a comment after it removes the marker and
the blanks that follow it, so the content stays.

**Reindent(document, indicator, amount)**: The edits that move a block to the left. For each line after the line of the
indicator that is indented deeper than the indicator, up to the first line of content that is not (blank lines do not
end the block), one edit removes at most `amount` leading spaces and never more than the line has. No edit for an amount
that is not positive.

**WithReindent(fix, document, indicator, next)**: Adds the `Reindent` edits to a fix that shortens the gap behind an
indicator (a hyphen or a question mark) when the token behind the indicator starts a block collection, because the lines
of that collection are indented relative to its first entry and have to move by the same number of characters. Any other
fix, a fix without edits, and a gap that does not shrink are returned unchanged.

**BlockScalarContent.Lines(document)**: The 1-based numbers of the lines that are the content of a literal or folded
block scalar: every line after the header line that starts before the end of the scalar token, which includes the blank
lines that follow the last text line of a keep-chomped scalar.

**BlockScalarContent.TokenOf(document, lineNumber)**: The scalar token whose content contains the line, or `null`.

#### Error Handling

Null arguments throw `ArgumentNullException`. There is no other failure mode: every document is valid input, and a
document without a block scalar gives an empty set. The unit performs no I/O.

#### Dependencies

- **SourceDocument**, **TokenStream**, **SourceToken**, **SourceLine** (rules subsystem) — the lines, the tokens, and
  their extents.
- **FixableRule** — the edit and fix types that the methods create.

#### Callers

- **DocumentStartRule** and **DocumentEndRule** — `RemoveMarker`.
- **ColonsRule** and **HyphensRule** — `WithReindent`.
- **TrailingSpacesRule** — `BlockScalarContent.Lines`, to leave the content of block scalars alone.
