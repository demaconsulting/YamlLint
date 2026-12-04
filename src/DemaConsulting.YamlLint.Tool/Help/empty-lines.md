---
title: empty-lines
summary: Rule empty-lines. Reports too many blank lines in a row, at start, or at end.
aliases:
  - blank-lines
tags:
  - reference
  - rule
order: 14
see-also:
  - rules
  - configuration
  - trailing-spaces
examples:
  - name: bad
    kind: source
    language: yaml
    save-as: gaps.yaml
    description: Three blank lines between two keys, one more than the default maximum of 2.
    content: |
      ---
      name: demo



      items:
        - one
  - name: check-bad
    kind: command
    language: shell
    description: Lint it. The problem is at line 5, the last blank line of the run. Exits 1.
    content: '{{tool}} gaps.yaml'
    exit: 1
    expect: '5:1'
  - name: good
    kind: source
    language: yaml
    save-as: tidy.yaml
    description: One blank line between the keys.
    content: |
      ---
      name: demo

      items:
        - one
  - name: check-good
    kind: command
    language: shell
    description: Lint the corrected file. Exits 0 and prints nothing.
    content: '{{tool}} tidy.yaml'
  - name: config-max
    kind: source
    language: yaml
    save-as: max-4.yaml
    description: A configuration that allows up to 4 blank lines in a row.
    content: |
      extends: default
      rules:
        empty-lines:
          max: 4
  - name: check-max
    kind: command
    language: shell
    description: Three blank lines are fine with a maximum of 4. Exits 0.
    content: '{{tool}} -c max-4.yaml gaps.yaml'
  - name: config-one
    kind: source
    language: yaml
    save-as: max-1.yaml
    description: A configuration that allows one blank line in a row.
    content: |
      extends: default
      rules:
        empty-lines:
          max: 1
          max-start: 0
          max-end: 0
  - name: check-one
    kind: command
    language: shell
    description: Three blank lines now exceed the maximum of 1. Exits 1.
    content: '{{tool}} -c max-1.yaml gaps.yaml'
    exit: 1
    expect: 'too many blank lines (3 > 1)'
---
Rule `empty-lines` reports a run of blank lines that is longer than allowed.
A blank line is an empty line, or a line that holds only spaces (then
`trailing-spaces` reports it too). The rule is an error in the `default`
preset and a warning in the `relaxed` preset.

## Reported as

`too many blank lines (3 > 2)` once for each run, at the last blank line of
the run, column 1. This file has three blank lines in a row, with the problem
at line 5 (full file: [[#bad]]):

```yaml
---
name: demo



items:
  - one
```

## How to fix

Fixable: yes. `yamllint --fix` deletes the surplus blank lines. Blank lines
inside a multi-line scalar can be part of its value; then the scalar is
written as a double-quoted scalar with the same value, with escapes in place
of the blank lines (more in [[fixing]]).

By hand:

1. Delete blank lines until the run is at most `max` long. Delete every blank
   line at the start of the file, and every one at its end after the final
   line break (a file ends with exactly one line break). Here one blank line
   is kept; none is also fine (full file: [[#good]]):

   ```yaml
   ---
   name: demo

   items:
     - one
   ```

2. If blank lines are part of your style, raise the limit in
   `.yamllint.yaml`:

   ```yaml
   rules:
     empty-lines:
       max: 4
   ```

3. To switch the rule off, set `empty-lines: disable` under `rules:` (more in
   [[directives]]).

## Options

- max: most blank lines in a row inside the file. Default `2`.
- max-start: most blank lines at the beginning of the file. Default `0`.
- max-end: most blank lines at the end of the file. Default `0`.

All three are unquoted whole numbers from 0 to 2147483647; a negative number,
a fraction, a quoted number, or text is an error
(`option "max-end" must be a whole number at least 0`). Option names are
case-sensitive, and an unknown name is an error. A run at the start uses
`max-start` and a run at the end uses `max-end`, not `max`. A file of only
blank lines uses both limits.
