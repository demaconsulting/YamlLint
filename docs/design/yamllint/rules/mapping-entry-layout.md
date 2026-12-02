### MappingEntryLayout

![Rules Structure](RulesView.svg)

#### Purpose

`MappingEntryLayout` finds the text that each entry of a mapping occupies and builds the edits that remove or reorder
entries. The fixes of `key-duplicates` (remove the entry before a repeat) and `key-ordering` (sort the entries) both
move whole entries with their comments, so one unit serves both and they agree on what belongs to an entry.

#### Data Model

`MappingEntryLayout` is an internal static class without state. Its results are immutable and safe for concurrent use.

- `MappingLayout` (internal sealed record): the `Text` that the offsets refer to, `IsFlow`, `FirstSharesLine` (the first
  entry of a block mapping starts after other text on its line, as in `- a: 1`), and `Entries`, a read-only list in
  document order.
- `EntryLayout` (internal sealed record): `SliceStart` (where the position of the entry starts, just after the
  terminator of the entry before it), `LeadStart` (the first line of its leading comments), `LineStart` (the start of
  the line with the key), `KeyStart`, `BodyEnd` (after the last character of the last line of the entry, before its
  terminator), and `Terminator` (empty at the end of the text). `SliceEnd` is `BodyEnd` plus the terminator.

For a block mapping the text from `SliceStart` to `LeadStart` is the gap (blank lines and detached comments) that stays
in place, the text to `LineStart` is the leading comments, the text to `KeyStart` is what precedes the key on its line,
and the text to `BodyEnd` is the key, the value, and the comments in them. For a flow mapping only `KeyStart` and
`BodyEnd` are used: the span of the entry.

#### Key Methods

**MappingEntryLayout.Read(document, mapping)**: Reads the layout of a mapping that `MappingKeyReader` found.

- *Returns*: the layout, or `null` when the mapping has no entry, when a token of an entry is beyond the tokens that
  were read, or when an entry other than the first does not start its line.

Algorithm for a block mapping: the last line of each entry is the last line that any token of the entry ends on, where a
token that ends at the start of a line (a block scalar) ends on the line before and the blank lines after a block scalar
are not counted. The leading comments of an entry are the comment lines directly above its key, up to the last line of
the entry before it, that are not indented deeper than the keys; the comment lines directly below an entry that are
indented deeper than the keys, and are above the leading comments of the next entry, belong to that entry. The first
entry of a mapping that shares its line has no leading comments, because they belong to what precedes it. Algorithm for
a flow mapping: the span of an entry is from the start of its key token to the largest end of its tokens.

**MappingEntryLayout.Reorder(layout, order)**: Builds the edits that put the entries in a new order. `order[i]` is the
index of the entry that goes to position `i`.

- *Returns*: the edits, none when the order is the one that the entries have.

For a block mapping each position is rebuilt from the gap of the position, the leading comments of the entry that goes
there, the text before the key of the position, the key and value of the entry, and the terminator of the position, so
that blank lines, indentation, and the end of the text stay with the position. One edit replaces the range from the
first position that changes to the last. For a flow mapping one edit per position that changes replaces the span of the
entry there with the span of the entry that goes there.

**MappingEntryLayout.Remove(layout, index)**: Builds the edit that removes an entry that another entry follows.

- *Returns*: the edit, or `null` for the last entry and for an index outside the entries.

A block entry is removed from its leading comments to the end of its terminator. The first entry that shares its line is
removed from its key up to the key of the next entry, or up to the leading comments of the next entry when it has some,
so that the next entry takes its place after the text that precedes it. A flow entry is removed from its key up to the
key of the next entry, which takes the comma and the blanks with it.

#### Error Handling

A `null` argument throws `ArgumentNullException`. Text with a syntax error never throws: the layout reads the tokens
that the stream allows to check, and a mapping that cannot be laid out gives `null`.

#### Dependencies

- **MappingKeyReader** — the mappings, entries, and token spans that the layout is built from.
- **SourceDocument** and **TokenStream** — the text, its lines with their terminators, and the positions of the tokens.
- **TextEdit** — the edits that the methods return.

#### Callers

- **KeyDuplicatesRule** — removes the entry before a repeated key.
- **KeyOrderingRule** — sorts the entries of a mapping.
