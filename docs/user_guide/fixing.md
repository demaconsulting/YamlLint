# Fixing Files

`--fix` repairs the formatting problems that have a safe fix and reports the others. It never changes a value; the
fixes that do (`truthy`, `octal-values`, `float-values`, and `key-ordering`) run only when you add `--unsafe-fixes`.
It changes only the files that need a change:

```bash
yamllint --fix .
yamllint --fix --dry-run .
yamllint --fix --unsafe-fixes --dry-run .
```

## What --fix Does

A fix run loops: it lints the text, applies the fixes of all fixable problems that do not overlap in one step, and
lints again, until no fixable problem is left, a pass makes no progress, or 10 passes are made.

A file keeps its encoding, its byte order mark, and its line ending style, except where the `new-lines` rule asks
for the other style; it is written through a temporary file in its folder, and only when its text changed. The rules
decide what is fixed: a rule that is disabled, a file that a rule ignores, and a line that a `# yamllint` directive
switches off are not changed. A file that does not parse is never changed and reports its `syntax` problem.

The report of a fix run lists, for each changed file, how many problems were fixed and by which rules, then the
total, and then the problems that remain, in the selected format, with the exit codes of a lint run for those
problems:

```text
bad.yaml: fixed 2 problems (line-length 1, trailing-spaces 1)
Fixed 2 problems in 1 file.
```

## The Data Guard

After every pass the tool compares the data that the text loads to with the data before, under two readings. YAML 1.1,
as yamllint's loader reads it: `yes` and `true` are the same value, `010` is the number 8, and a plain `8` is not the
quoted string `"8"`. And the core schema of YAML 1.2, which other loaders follow: `yes` is text, `010` is the number 10,
and only `true` and `false` are booleans. Comments, spacing, quoting style, and the names of anchors do not matter.

A fix never changes what the YAML loads to under either reading. That is why a plain `--fix` leaves `yes` alone: writing
`true` would keep the YAML 1.1 value but turn text into a boolean for a YAML 1.2 loader. A pass that would change the
data is not applied: the fixes that would change it are refused, the others are applied, and each refused fix is
printed as a note such as `a.yaml:3:5: not fixed (colons): the fix would change the data that the file loads to`.

## Unsafe Fixes

`--unsafe-fixes`, valid only together with `--fix` (also with `--dry-run`), also runs the fixes of four rules, which
change how a value is written or the order of keys:

- `truthy` writes `true` or `false` for `yes`, `On`, `off`, and the like. A YAML 1.2 loader reads `yes` as text.
- `octal-values` writes `010` as `8`. A YAML 1.2 loader reads `010` as 10, so the value changes for it.
- `float-values` writes `.5` as `0.5`.
- `key-ordering` sorts the keys of a mapping, which may have been ordered on purpose.

The option also lets `line-length` write a single-quoted or double-quoted value with line breaks, whose line is too
long, as a folded block scalar (`>-`, `>`, or `>+`) with the same value; see *Fixing Long Lines*.

Each of these still keeps the value that YAML 1.1 loads (the check of the guard), and a rule may change only what it
declares. Review the result, or run with `--dry-run` first. Without the option the problems stay, and the report says
how many the option would fix, for example `3 problems can also be fixed with --unsafe-fixes (...)`. A lint run says
`can be fixed with --fix --unsafe-fixes`.

The rule `key-duplicates` is never fixed, with or without the option: every way to resolve a repeated key (delete an
entry, merge the values, rename a key) changes the data in a way that only you can choose, and deleting an entry could
silently lose its value. It stays reported, and the exit code stays 1 while it is an error.

## Dry Run

`--dry-run` shows what would change as a unified diff and writes nothing; it exits with code 1 when any file would
change, so that it can gate a pipeline. It needs `--fix`.

With `--format json` every problem has a `fixable` field (a plain `--fix` has a fix for it) and an `unsafeFixable` field
(only `--fix --unsafe-fixes` has one), the summary has the count `unsafeFixable`, and a fix run adds a `fix` object with
the counts, the files that changed or had a refused fix, and the diff of a dry run.

## Rules and Fixes

These rules have a fix (the help card of each rule says exactly what is left). The fixes of the rules marked `yes` and
`partial` are safe and run with `--fix`; the rules marked `unsafe` need `--unsafe-fixes`; `no` means that the rule is
only reported:

| Rule | Fixable | What the fix does |
| --- | --- | --- |
| `trailing-spaces` | partial | Removes the trailing whitespace; a block scalar line with spaces stays (see below) |
| `new-line-at-end-of-file` | partial | Adds the file's line break; a block scalar may stay (see below) |
| `new-lines` | yes | Gives every line the expected terminator |
| `empty-lines` | partial | Removes surplus blank lines; blank lines that are part of a scalar stay (see below) |
| `document-start`, `document-end` | partial | Adds or removes the marker; a marker that separates two documents stays |
| `colons`, `commas`, `hyphens` | yes | Sets the gaps to the allowed spaces; nested blocks and commas move along |
| `braces`, `brackets` | partial | Sets the spaces inside; a forbidden collection is not rewritten |
| `comments` | yes | Adds the space after `#` and the spaces in front of a comment |
| `comments-indentation` | yes | Indents the comment like the content after it, or before it when that is nearer |
| `indentation` | partial | Re-indents lines with their blocks; block scalar lines with other indentation stay |
| `line-length` | partial | See *Fixing Long Lines* |
| `truthy` | unsafe | Writes `true` or `false` for `yes`, `On`, `off`, and the like (the first allowed word) |
| `octal-values` | unsafe | Writes `010` as `8` and `0o10` as `'0o10'`; `%YAML 1.2` documents stay |
| `float-values` | unsafe | Writes `.5` as `0.5` and `1.0e-3` as `0.001`; `.nan` and `.inf` stay |
| `empty-values` | partial | Writes `null` after the colon or hyphen; the key of `{key:}` stays |
| `key-duplicates` | no | Never fixed: a repeated key is reported for you to resolve |
| `key-ordering` | unsafe | Sorts the entries of a mapping with their comments; only the key order changes |
| `quoted-strings` | partial | Adds, changes, or removes quotes and keeps the value under both schemas |
| `anchors` | partial | Renames a repeated anchor and its aliases, removes an unused one; undeclared aliases stay |

`yamllint help rules` shows which rules the installed version fixes, and `yamllint help fixing` explains the details.

## Block Scalars

The fixes never change how a scalar is written. A literal (`|`) or folded (`>`) block scalar stays one, and a plain or
quoted scalar that spans lines keeps its quotes. Spaces and blank lines that are part of the value of a scalar are
therefore not removed or rewritten; `--fix` prints a note on stderr for each and the problem stays reported:

```text
a.yaml:3:6: not fixed (trailing-spaces): the spaces at the end of a line of a block scalar are part of its value; remove them by hand if the value may change
```

What is fixed and what stays:

- The spaces after the header of a block scalar (`|  `), and a line of spaces that is not longer than the indentation of
  the block, are not part of the value: they are removed.
- The spaces at the end of a line of text of a block scalar are part of the value: `not fixed (trailing-spaces)`.
- Blank lines inside a block scalar, before its first line, or kept at its end by the `+` chomping indicator are part of
  the value: `not fixed (empty-lines)`. Blank lines after a block scalar that is clipped (the default) or stripped (`-`)
  are not part of the value: they are removed.
- A block scalar with the `|`, `>`, `|+`, or `>+` indicator that ends the file without a line break has no final line
  break in its value: `not fixed (new-line-at-end-of-file)`. With `|-` or `>-` the line break is added.
- In a plain or quoted scalar that spans lines, trailing white space that a loader drops when it folds the lines is
  removed; an escaped white space and blank lines (each is a line break of the value) stay with a note.

## Fixing Long Lines

For `line-length` only the lines over the limit change, and the paragraph of a folded scalar that holds one. The fix
keeps how every value is written, and applies a change only when every line that it writes fits and no other enabled
rule reports a new problem:

- A comment on a line of its own is re-wrapped (its indentation and number signs stay, a bare `#` ends a paragraph, a
  URL is never broken, and directives are left alone).
- A plain, single-quoted, or double-quoted scalar is wrapped in its style at single spaces, which keeps the value, with
  its next lines two spaces deeper than its key or entry; a value that does not fit behind its key moves to the next
  line. A double space or a tab is never a place to break.
- In a folded block scalar (`>`), the paragraph that holds the long line is re-flowed as a whole; more-indented lines,
  blank lines, the header, and the chomping stay.
- A flow collection is split after its commas, and the header of a block scalar that does not fit behind its key moves
  to the line below it.
- With `--unsafe-fixes`, a quoted value with line breaks becomes a folded block in which each line break is a blank
  line. A value with a control character, a carriage return or another line break than a line feed, a line that ends
  in white space, more blank lines than `empty-lines` allows, or a comment behind it is not folded, and neither is a
  value whose folded block would take in the blank or comment lines below it, or end the file with a blank line. When
  the fold is not possible or is refused, the value is wrapped in place, as without the option.

The fix never rewrites a value in another style, and never moves a comment off its line. These lines stay, and
`--fix` prints a note on stderr for each, such as:

```text
a.yaml:4:121: not fixed (line-length): cannot shorten without changing how the value is written; reflow by hand, or use `>` if the line breaks don't matter
```

The lines that stay are:

- A line in a literal block scalar (`|`), whose line breaks are part of the value.
- A line with a comment behind a value, a key, a flow collection, or a block header, for example the version comment of
  a pinned action (`uses: owner/repo@SHA  # v1.2.3`), which tools update together with the SHA. A `# yamllint`
  directive behind content is such a comment too: it stays on its line, so that it still applies to that line.
- A key that is too long (also an explicit `? key`), a word that is longer than the limit (when the rule does not
  accept it), text with only double spaces, a flow collection that cannot be wrapped exactly, a more-indented line of a
  folded scalar, and a break that another rule would report.
- An alias, an anchor, and a tag, without a note.

## What Stays Reported

What stays after `--fix` is limited to YAML that does not parse, to a repeated key (`key-duplicates`), to the problems
of the four unsafe rules while you do not use `--unsafe-fixes`, to the long lines that *Fixing Long Lines* lists, which
`--fix` reports with a `not fixed (line-length): REASON` note, and to a few rare forms where the only fix would change
what a loader reads: a document marker `---` that would add a document to a file of only `...` markers, a space before a
colon after a tag with no key (`!!null : a`), the empty key of `{ : }`, the odd indentation of tabs or of the explicit
key forms `? a` and `: b` that follow each other, `.nan` and `.inf` that `float-values` forbids, a double-quoted string
with an escape that single quotes cannot hold, a quoted string whose plain spelling is another type for a YAML 1.1 or
YAML 1.2 loader (`'1e3'`), and an alias that is not declared.

The fixer of the library is the same engine; see *Using the Library*.
