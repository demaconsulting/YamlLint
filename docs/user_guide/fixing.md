# Fixing Files

`--fix` fixes the problems that have a fix and reports the others. It changes only the files that need a change:

```bash
yamllint --fix .
yamllint --fix --dry-run .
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

After every pass the tool compares the data that the text loads to with the data before. The comparison follows YAML
1.1 as yamllint's loader does: `yes` and `true` are the same value, `010` is the number 8, and a plain `8` is not the
quoted string `"8"`; comments, spacing, quoting style, and the names of anchors do not matter.

A fix never changes what the YAML loads to, with one deliberate exception: `key-ordering` reorders the keys of a
mapping. A pass that would change the data is not applied: the fixes that would change it are refused, the others are
applied, and each refused fix is printed as a note such as
`a.yaml:3:5: not fixed (colons): the fix would change the data that the file loads to`.

## Dry Run

`--dry-run` shows what would change as a unified diff and writes nothing; it exits with code 1 when any file would
change, so that it can gate a pipeline. It needs `--fix`.

With `--format json` every problem has a `fixable` field, and a fix run adds a `fix` object with the counts, the files
that changed or had a refused fix, and the diff of a dry run.

## Rules and Fixes

These rules have a fix (the help card of each rule says exactly what is left):

| Rule | Fixable | What the fix does |
| --- | --- | --- |
| `trailing-spaces` | partial | Removes the trailing whitespace; a block scalar line with spaces stays reported |
| `new-line-at-end-of-file` | yes | Adds the line break that the file already uses |
| `new-lines` | yes | Gives every line the expected terminator |
| `empty-lines` | yes | Removes surplus blank lines; a multi-line scalar is rewritten with the same value |
| `document-start`, `document-end` | partial | Adds or removes the marker; a marker that separates two documents stays |
| `colons`, `commas`, `hyphens` | yes | Sets the gaps to the allowed spaces; nested blocks and commas move along |
| `braces`, `brackets` | partial | Sets the spaces inside; a forbidden collection is not rewritten |
| `comments` | yes | Adds the space after `#` and the spaces in front of a comment |
| `comments-indentation` | yes | Indents the comment like the content after it, or before it when that is nearer |
| `indentation` | partial | Re-indents lines with their blocks; block scalar lines with other indentation stay |
| `line-length` | partial | See *Fixing Long Lines* |
| `truthy` | yes | Writes `true` or `false` for `yes`, `On`, `off`, and the like (the first allowed word) |
| `octal-values` | partial | Writes `010` as `8` and `0o10` as `'0o10'`; `%YAML 1.2` documents stay |
| `float-values` | partial | Writes `.5` as `0.5` and `1.0e-3` as `0.001`; `.nan` and `.inf` stay |
| `empty-values` | partial | Writes `null` after the colon or hyphen; the key of `{key:}` stays |
| `key-duplicates` | partial | Keeps the last entry of a repeated key and removes earlier ones; merge keys stay |
| `key-ordering` | partial | Sorts the entries of a mapping with their comments; only the key order changes |
| `quoted-strings` | partial | Adds, changes, or removes quotes and keeps the value; some values stay |
| `anchors` | partial | Renames a repeated anchor and its aliases, removes an unused one; undeclared aliases stay |

`yamllint help rules` shows which rules the installed version fixes, and `yamllint help fixing` explains the details.

## Fixing Long Lines

For `line-length` only the lines over the limit change. A comment on a line of its own is re-wrapped (its indentation
and number signs stay, a bare `#` ends a paragraph, a URL is never broken, and directives are left alone). A plain,
single-quoted, or double-quoted scalar and a folded block scalar are wrapped at single spaces, which keeps the value,
and a value that does not fit behind its key moves to the next line. A flow collection is split after its commas. A
comment behind content moves to a line of its own above it. When none of these makes the lines fit (a word longer than
the limit, when the rule does not accept long words, or a literal block scalar), the value is rewritten as a
double-quoted scalar with escaped line continuations. A key that is too long becomes an explicit key with a
double-quoted scalar, the header of a block scalar that does not fit behind its key moves to the line below it, and a
list item in a comment that is one long URL puts the URL on a line of its own. An alias, an anchor, a tag, and a number
that is too long stay.

## What Stays Reported

What stays after `--fix` is limited to YAML that does not parse, and to a few rare forms where the only fix would change
what a loader reads: a document marker `---` that would add a document to a file of only `...` markers, a space before a
colon after a tag with no key (`!!null : a`), the empty key of `{ : }`, the odd indentation of tabs or of the explicit
key forms `? a` and `: b` that follow each other, `.nan` and `.inf` that `float-values` forbids, a double-quoted string
with an escape that single quotes cannot hold, and an alias that is not declared.

The fixer of the library is the same engine; see *Using the Library*.
