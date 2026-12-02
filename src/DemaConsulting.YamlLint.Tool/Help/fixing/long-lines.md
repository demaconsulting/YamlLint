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
    description: A key of 86 characters. A key cannot be broken over two lines, so no fix can shorten the line.
    content: |
      ---
      a_key_that_is_far_too_long_to_wrap_because_a_key_cannot_be_broken_over_two_lines_ok: 1
  - name: remaining
    kind: command
    language: shell
    description: The fix leaves the problem and reports it as a lint run does. Exits 1.
    content: '{{tool}} --fix stuck.yaml'
    exit: 1
    expect: '(line-length)'
---
The rule `line-length` is the hardest one to fix, because a line can be
shortened in many ways and only some keep the value. `yamllint --fix` changes
only the lines that are over the limit, so that the diff stays small, and it
never changes the value that the YAML loads to.

**What it does.**

- A comment on its own line is wrapped at spaces, keeping its number sign and
  indentation. A bare `#` line separates paragraphs. A URL is a word and is
  never broken. A list item (`- `, `* `, `1. `) is wrapped with a hanging
  indent under its text, and commented-out YAML (`# key: value`) with a
  hanging indent of two spaces. A word that is longer than the limit stays
  whole, and gives up the spaces that indent it when the rule then accepts it.
- A plain, single-quoted, or double-quoted scalar breaks at single spaces. YAML
  folds the break back into one space, so the value is the same. A folded block
  scalar (`>`) breaks at spaces too.
- A flow collection (`[a, b]` or `{a: 1}`) breaks after commas.
- A comment after a value, or after the header of a block scalar, moves to the
  line above it, when the value then fits; a comment after the last line of a
  scalar that spans lines moves above the first line of the scalar.
- A value that cannot start behind its key moves to the next line.
- As a last resort a value becomes a double-quoted scalar with `\` at the end
  of its lines. The tool does this for a long word when the rule does not allow
  one, and for a literal block scalar (`|`), whose lines cannot be broken. A
  plain scalar that is not a string, such as a number, is never rewritten.

**What it leaves.** These lines stay as problems; `yamllint help line-length`
says how to fix them by hand:

- A comment that is a directive or a shebang, a list item that is one long URL,
  and a comment that is one long word after the number sign when the rule does
  not accept it.
- A key, an alias (`*name`), an anchor, or a tag: they are never broken.
- A line that the data check refuses to change.

The file from
[[#stuck]]
has a key that is too long. The command from
[[#remaining]]
leaves the line and reports it. See [[fixing]] for the other rules and
[[line-length]] for the rule.
