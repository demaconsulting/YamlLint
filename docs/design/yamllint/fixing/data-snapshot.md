### DataSnapshot

![Fixing Structure](FixingView.svg)

#### Purpose

`DataSnapshot` is the parse-equivalence guard of every fixing pass. It reads the data that a YAML text loads to, in a
form that two texts can be compared by, so that the engine can check that a fix changed how the YAML is written and not
what it says.

#### Data Model

- `DataSnapshot` (internal sealed class): the root nodes of the documents of the text. It is immutable once read and
  safe for concurrent use.
- A private node class: the kind (scalar, sequence, mapping, or alias), the tag (empty when there is none), the
  canonical value of a scalar or the node that an alias refers to, and the child nodes (the items of a
  sequence, or the keys and values of a mapping in turn).
- `DataRelaxation` (internal flags enumeration of the rules subsystem): `None`, `KeyOrder`, and `DuplicateKeys`.

#### Key Methods

**TryRead(text)**: Reads the data of a text.

- *Returns*: the snapshot, or `null` when the text is not well-formed YAML.
- *Preconditions*: `text` is not `null`.

Algorithm: read the events of the YamlDotNet parser and build the nodes. A plain scalar is stored as the canonical form
that `ScalarResolver` gives it under the rules of YAML 1.1, so that `yes`, `Yes`, and `true` are one value and `010` and
`8` are one value; every other scalar (quoted or block) is stored by its text with a marker that it is text, so a quoted
`"true"` differs from a plain `true`, and a scalar with a tag is stored by its raw text and its tag, except that a tag
of the core schema that only states what the scalar already is (`!!str` on any scalar, or `!!bool`, `!!int`, `!!float`,
or `!!null` on a plain scalar that resolves to that type) is dropped, so `!!bool yes` and `true` are one value. An
anchor is not stored; an alias is stored as a digest of the description of the node that it refers to, which makes the
renaming of an anchor and of its aliases invisible, and also the move or the removal of other entries, and makes any
change of what an alias refers to visible (an alias whose anchor is not known has no digest); a repeated anchor name in
a document refers to the node that was last defined before the alias, as a loader does, and anchors do not cross
documents. The digests are computed once for each node that an alias refers to, so aliases of large nodes cost little.
Comments, styles of collections, spacing, document markers, and the names of anchors are left out. Line breaks in a
scalar are as YamlDotNet delivers them, so CRLF and LF inside scalars do not matter.

**IsEquivalentTo(other, relaxation)**: Compares two snapshots.

- *Returns*: true when the descriptions of the two snapshots are equal.

Algorithm: write the canonical description of each snapshot, with length prefixes so that it is unambiguous, and
compare the descriptions. With `KeyOrder` or `DuplicateKeys` the entries of a mapping are written sorted, so that their
order does not matter. With `DuplicateKeys` a key that occurs more than once is written once, with its last value, as a
loader that keeps the last value sees it. Values, node kinds, tags, the order of a sequence, the number and order of the
documents, and the merge key `<<` always count.

#### Error Handling

A text that does not parse gives `null` instead of an exception; `YamlException` and `InvalidOperationException` of the
parser are the only exceptions that are handled. Null arguments throw `ArgumentNullException`. The unit performs no I/O.

#### Dependencies

- **ScalarResolver** (rules subsystem) — the YAML 1.1 value of a plain scalar.
- **DataRelaxation** (rules subsystem) — the differences that a rule may declare.
- **YamlDotNet** (OTS) — the event parser.

#### Callers

- **DocumentFixer** — reads the baseline of a pass and the result of a set of fixes, and compares them.
