### MappingKeyReader

![Rules Structure](RulesView.svg)

#### Purpose

`MappingKeyReader` reads the mappings of the token view and the keys of each. The rules `key-duplicates` and
`key-ordering` both need to know, for every mapping, the keys of its entries in order, and a later fix needs to know
which tokens belong to each entry, so that it can remove or move one entry with its value and nothing else. One reader
serves all of them, so that they agree on what a mapping and a key are.

#### Data Model

`MappingKeyReader` is an internal static class without state. Its results are immutable and safe for concurrent use.

- `MappingKeys` (internal sealed record): `StartTokenIndex` (the block mapping start or the opening brace),
  `EndTokenIndex` (the block end or the closing brace, or the number of checked tokens for a mapping that a syntax error
  left open), `IsFlow`, and `Entries`, a read-only list in document order.
- `MappingKeyEntry` (internal sealed record): `KeyTokenIndex` (the key token that starts the entry: the empty token of a
  simple key or the question mark of an explicit key), `ScalarTokenIndex` and `Key` (the scalar token that directly
  follows the key token and its decoded value, or -1 and `null`), and `EndTokenIndex` (the first token after the entry).

The tokens from `KeyTokenIndex` up to, but not including, `EndTokenIndex` are the key, the value indicator, and the
whole value of the entry, with every nested collection. The comma after an entry of a flow mapping and the block end of
a block mapping are not part of it; the comments are found through the comment view of the stream.

#### Key Methods

**MappingKeyReader.Read(stream)**: Reads the mappings of a token view.

- *Parameters*: `TokenStream stream` - the token view; must not be `null`.
- *Returns*: `IReadOnlyList<MappingKeys>` in the order in which the mappings start, outer before inner; empty for text
  that has no mapping.

Algorithm: the reader follows the tokens that rules may check (`TokenStream.CheckedCount`) with a stack of the
collections that are open, as yamllint does.

1. A block mapping start or an opening brace pushes a mapping; a block sequence start or an opening bracket pushes a
   sequence.
2. A block end, a closing brace, or a closing bracket pops the innermost collection. A mapping that is popped closes its
   open entry at the index of this token and is kept.
3. A key token starts an entry only when the innermost collection is a mapping, so the key of a single pair in a flow
   sequence (`[a: 1]`) is not an entry of a mapping. It closes the entry that was open at its own index. When the next
   token is a scalar, that scalar and its decoded value are the key; a key with an anchor or a tag in front of its
   scalar, an alias, or a collection has no key text and is still an entry, so that the entry before it has an end.
4. A comma directly inside a flow mapping closes the open entry at the index of the comma.
5. The mappings that a syntax error left open are closed at the number of checked tokens.

#### Error Handling

A `null` token view throws `ArgumentNullException`. Text with a syntax error never throws: the reader reads the tokens
that the stream allows to check.

#### Dependencies

- **TokenStream** — the tokens, their kinds and values, and the number of tokens that may be checked.

#### Callers

- **KeyDuplicatesRule** and **KeyOrderingRule** — compare the keys of each mapping.
- **MappingEntryLayout** — builds the edits that remove or reorder entries from their token spans.
