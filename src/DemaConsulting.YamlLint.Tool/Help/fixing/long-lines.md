---
title: Fixing long lines
summary: How --fix shortens lines for line-length, and which lines it leaves.
tags:
  - reference
see-also:
  - line-length
  - fixing
examples:
  - name: stuck
    kind: source
    language: yaml
    save-as: stuck.yaml
    description: An anchor that makes the line 92 characters. An anchor cannot be broken over two lines, so no fix can shorten the line.
    content: |
      ---
      key: &an_anchor_that_is_far_too_long_to_wrap_because_it_cannot_be_broken_over_two_lines_ok 1
  - name: remaining
    kind: command
    language: shell
    description: The fix leaves the problem and reports it as a lint run does. Exits 1.
    content: '{{tool}} --fix stuck.yaml'
    exit: 1
    expect: '(line-length)'
  - name: pinned
    kind: source
    language: yaml
    save-as: pinned.yaml
    description: A pinned action whose version comment makes the line 92 characters.
    content: |
      ---
      steps:
        - uses: actions/checkout@0123456789abcdef0123456789abcdef01234567  # v4.1.1 pinned by SHA
  - name: fix-pinned
    kind: command
    language: shell
    description: The fix keeps the comment on its line and says why. Exits 1.
    content: '{{tool}} --fix pinned.yaml'
    exit: 1
    expect: 'a comment is never moved off its line'
  - name: quoted
    kind: source
    language: yaml
    save-as: quoted.yaml
    description: A double-quoted value with line breaks, on a line of 89 characters.
    content: |
      ---
      message: "First line of the message, long enough to wrap.\nSecond line.\n\nThird line.\n"
  - name: fix-quoted
    kind: command
    language: shell
    description: With --unsafe-fixes the value becomes a folded block. Exits 0.
    content: '{{tool}} --fix --unsafe-fixes quoted.yaml'
---
The rule `line-length` is the hardest one to fix, because a line can be
shortened in many ways and only some keep the value and how it is written.
`yamllint --fix` changes only the lines that are over the limit, and the
paragraph of a folded scalar that holds one. It never changes the value that
the YAML loads to, never changes the style of a value, and never moves a
comment off its line. A line that it cannot shorten that way stays, with a
note that says why.

## What it does

- A comment on its own line is wrapped at spaces, keeping its number sign and
  indentation. A bare `#` line separates paragraphs. A URL is a word and is
  never broken. A list item (`- `, `* `, `1. `) is wrapped with a hanging
  indent under its text, and commented-out YAML (`# key: value`) with a
  hanging indent of two spaces. A word that is longer than the limit stays
  whole, and gives up the spaces that indent it when the rule then accepts it.
- A plain, single-quoted, or double-quoted scalar breaks at single spaces, in
  its style. YAML folds the break back into one space, so the value is the
  same. Its next lines are indented two spaces deeper than its key or entry.
  A double space or a tab is never a place to break.
- In a folded block scalar (`>`), the paragraph that holds the long line is
  re-flowed as a whole, so that no short line is left behind. More-indented
  lines, blank lines, the header, and the chomping indicator stay.
- A flow collection (`[a, b]` or `{a: 1}`) breaks after commas, but only when
  every line then fits.
- A value that cannot start behind its key moves to the next line.
- A list item in a comment that is one long URL keeps its marker on a line
  and puts the URL on the next line.
- With --unsafe-fixes, a quoted value with line breaks (`"a\nb"`) becomes a
  folded block (`>-`, `>`, or `>+`) in which each line break is a blank line
  (full file: [[#quoted]]). A value with a control character, a carriage
  return, a line that ends in white space, a comment behind it, or blank or
  deeper comment lines below it that the block would take in, is not folded:
  it is wrapped in place, as without the option. Without the option the value
  is wrapped in place, and when only the fold would help, the report says
  `can also be fixed with --unsafe-fixes`.

A fix is applied only when every line it writes fits, the data is the same,
and no other enabled rule reports a new problem.

## What it leaves

These lines stay as problems. The fix prints a note on stderr for each one,
`FILE:LINE:COLUMN: not fixed (line-length): REASON`, and the JSON report lists
them under `refused`:

- A line in a literal block scalar (`|`): its line breaks are part of the
  value. Reflow it by hand, or use `>` if the line breaks don't matter.
- A line with a comment behind a value, a key, a flow collection, or a block
  header. The comment is never moved, so that a version comment such as
  `uses: owner/repo@SHA  # v1.2.3` stays with its SHA (full file: [[#pinned]]).
  A `# yamllint` directive behind content stays on its line too.
  Shorten the comment or the value by hand.
- A key that is too long, also an explicit key (`? key`): shorten the key.
- A word, a run of double spaces, or a tagged value that no break at a single
  space can make fit.
- A flow collection that cannot be wrapped exactly: write it as a block list
  or mapping.
- A more-indented line of a folded scalar, and a folded paragraph with white
  space at a line end or an indentation indicator.
- A break that another rule would report, such as an `indentation` problem.
- A comment on its own line that is a directive or a shebang, a comment that
  is one long word when the rule does not accept it, and an alias (`*name`),
  an anchor, or a tag, which have no note.

An anchor that is too long cannot be broken over two lines, so --fix leaves
the line and reports it as a lint run does, and exits 1 (full file:
[[#stuck]]).
