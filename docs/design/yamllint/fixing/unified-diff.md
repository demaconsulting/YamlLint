### UnifiedDiff

![Fixing Structure](FixingView.svg)

#### Purpose

`UnifiedDiff` creates the unified diff of two texts, which is what a dry run of fixing shows instead of writing the
file. It is a small, self-contained implementation of the format of `diff -u`.

#### Data Model

- `UnifiedDiff` (internal static class): no state.
- The unit works on lists of lines, each with its line terminator, and on an edit script of unchanged, removed, and
  added lines.

#### Key Methods

**Create(path, original, modified)**: Creates the diff.

- *Returns*: the diff with line feeds as line breaks; the empty string when the texts are equal.
- *Preconditions*: no argument is `null`.

Algorithm: split both texts into lines that keep their terminators, so that a change of the line ending shows as a
changed line. Strip the common first and last lines, compute the edit script of the rest as the longest common
subsequence of the lines, and when the product of the numbers of the remaining lines exceeds four million cells fall
back to one block of removed lines and one of added lines around the common ends, because the minimal diff would take
too long. Write the header `--- a/path` and `+++ b/path`, then the hunks: each change has three lines of context, and
changes that are at most six unchanged lines apart are one hunk. A hunk starts with `@@ -start,count +start,count @@`;
removed lines come before the added lines of the same change. A last line without a terminator is followed by the line
`\ No newline at end of file`.

#### Error Handling

Null arguments throw `ArgumentNullException`. There is no other failure mode: every pair of texts has a diff. The unit
performs no I/O.

#### Dependencies

N/A - the unit uses only .NET base class library types.

#### Callers

- **YamlFixer** (through `FixedFile.ToUnifiedDiff`) — the diff of a fixed file.
