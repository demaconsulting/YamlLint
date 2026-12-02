### TextEditor

![Fixing Structure](FixingView.svg)

#### Purpose

`TextEditor` applies a set of text edits to a text at once and collects the edits of one pass without conflicts. All
edits of a pass refer to the same original text, so the order in which the fixes were found does not matter, and the
engine can combine the fixes of many rules in one step.

#### Data Model

- `TextEditor` (internal sealed class): the list of accepted edits, sorted by start and then by length. An instance
  collects the edits of one pass and is not safe for concurrent use; the static methods are stateless.
- `TextEdit` (internal readonly record struct of the rules subsystem): the start, the length, and the replacement, with
  `ConflictsWith`.

Invariant: the accepted edits do not conflict with each other.

#### Key Methods

**TryAdd(edits)**: Adds the edits of one fix.

- *Returns*: true when all edits were accepted, false when none was added.
- *Preconditions*: `edits` is not `null`.
- *Postconditions*: either every edit of the fix is accepted, in sorted position, or the editor is unchanged.

Algorithm: the edits of the fix must not conflict with each other, and none may conflict with an accepted edit. Two
edits conflict when their ranges intersect, when an insertion lies inside a replacement, or when two insertions are at
the same offset (their order would be arbitrary); an insertion that touches a replacement and two adjacent replacements
do not conflict. The accepted edits do not overlap, so only the neighbors of the position of a new edit are compared;
the position is found by binary search.

**Apply(text, edits)**: Applies edits to a text.

- *Returns*: the text with every edit applied.
- *Preconditions*: `text` and `edits` are not `null`; the edits refer to `text`.

Algorithm: sort the edits by start and then by length, so that an insertion at an offset comes before a replacement that
starts there, and write the pieces of the text between the edits and the replacements into one builder. An edit with a
negative start or length, or whose range ends behind the text (checked without adding start and length, so that it
cannot overflow), or two edits that conflict, throw `ArgumentException`, which a correct caller never causes, because
the engine collects the edits with `TryAdd` first.

**IsNoOp(text, edit)**: Tells whether the characters that the edit replaces already are its replacement; an edit
outside the text is not a no-op.

#### Error Handling

Conflicts and ranges outside the text are detected: `TryAdd` answers false, and `Apply` throws `ArgumentException`.
Null arguments throw `ArgumentNullException`. The unit performs no I/O.

#### Dependencies

- **TextEdit** (rules subsystem) — the edit and its conflict rule.

#### Callers

- **DocumentFixer** — collects the edits of a pass, applies them, and drops fixes that change nothing.
