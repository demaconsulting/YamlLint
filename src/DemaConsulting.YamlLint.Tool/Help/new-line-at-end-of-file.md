---
title: new-line-at-end-of-file
summary: Rule new-line-at-end-of-file. Reports a file whose last line has no line break.
aliases:
  - final-newline
tags:
  - reference
  - rule
order: 12
see-also:
  - rules
  - configuration
  - new-lines
examples:
  - name: bad
    kind: snippet
    language: yaml
    save-as: no-final-newline.yaml
    description: A file whose last line, name, has no line feed after it. The tests supply this file.
    content: |-
      ---
      name: demo
  - name: check-bad
    kind: command
    language: shell
    description: Lint that file. The problem is at line 2, column 11. Exits 1.
    content: '{{tool}} no-final-newline.yaml'
    exit: 1
    expect: 'no new line character at the end of file'
  - name: good
    kind: source
    language: yaml
    save-as: final-newline.yaml
    description: The same text followed by a line feed.
    content: |-
      ---
      name: demo
  - name: check-good
    kind: command
    language: shell
    description: Lint the corrected file. Exits 0 and prints nothing.
    content: '{{tool}} final-newline.yaml'
  - name: config-off
    kind: source
    language: yaml
    save-as: no-final-newline-check.yaml
    description: A configuration that turns the rule off. Save it as .yamllint.yaml to use it.
    content: |
      extends: default
      rules:
        new-line-at-end-of-file: disable
  - name: check-off
    kind: command
    language: shell
    description: With the rule disabled the first file passes. Exits 0.
    content: '{{tool}} -c no-final-newline-check.yaml no-final-newline.yaml'
---
Rule `new-line-at-end-of-file` reports a file that is not empty and does not
end with a line feed. Both `\n` and `\r\n` count as a line break. The rule is
an error in the `default` and `relaxed` presets.

Several blank lines at the end of a file are the rule `empty-lines`, not this
one.

## Reported as

`no new line character at the end of file` at the last line, one column after
its last character: `name: demo` on the second line, after the line `---`, is
`2:11`. The text below is a file whose last line has no line break after it
(full file: [[#bad]]):

```yaml
---
name: demo
```

The runner of the help examples cannot save such a file, so the tests supply
`no-final-newline.yaml`; to try it, save the text without pressing Enter at
the end.

## How to fix

Fixable: partial. `yamllint --fix` adds the final line break (more in
[[fixing]]). A block scalar (`|`, `>`, `|+`, or `>+`) that ends the file
without a line break has no final line break in its value, so adding one
would change the value. The fix never changes how a scalar is written: it
leaves the file as it is and the problem stays reported with
`not fixed (new-line-at-end-of-file): ...` and a reason. A scalar with the
`-` chomping indicator (`|-` or `>-`) is fixed.

By hand:

1. Add one line break at the end of the file, so that the same text is
   followed by one line feed (full file: [[#good]], whose saved file always
   ends that way). In most editors, enable "insert final newline". In a
   script, write the text with a final `\n`.
2. In a repository, a `.editorconfig` line `insert_final_newline = true`
   keeps editors consistent.
3. To switch the rule off for the project, set
   `new-line-at-end-of-file: disable` under `rules:` in `.yamllint.yaml`.

To skip one file, put `# yamllint disable-file` on its first line.

## Options

None. A configuration that gives this rule an option is an error.
