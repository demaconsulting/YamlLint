---
title: Directives
summary: Comments that switch rules off for lines, ranges, or whole files.
aliases:
  - disable
  - suppress
tags:
  - reference
order: 4
see-also:
  - rules
  - configuration
  - syntax
examples:
  - name: ranged
    kind: source
    language: yaml
    save-as: ranged.yaml
    description: One long line inside a disable and enable pair.
    content: |
      ---
      # yamllint disable rule:line-length
      description: This sentence has many separate words, so this line is longer than eighty characters.
      # yamllint enable rule:line-length
      name: demo
  - name: check-ranged
    kind: command
    language: shell
    description: The long line is not reported. Exits 0 and prints nothing.
    content: '{{tool}} ranged.yaml'
  - name: single
    kind: source
    language: yaml
    save-as: single.yaml
    description: Two long lines; only the one after the own-line comment is covered.
    content: |
      ---
      # yamllint disable-line rule:line-length
      description: This sentence has many separate words, so this line is longer than eighty characters.
      summary: This second sentence also has many separate words, so it is longer than eighty characters.
  - name: check-single
    kind: command
    language: shell
    description: Only the second long line, line 4, is reported. Exits 1.
    content: '{{tool}} single.yaml'
    exit: 1
    expect: '4:81'
  - name: inline
    kind: source
    language: yaml
    save-as: inline.yaml
    description: A disable-line comment at the end of the line it covers.
    content: |
      ---
      description: This sentence has many separate words, so this line is longer than eighty characters.  # yamllint disable-line rule:line-length
  - name: check-inline
    kind: command
    language: shell
    description: The long line is covered. Exits 0.
    content: '{{tool}} inline.yaml'
  - name: whole-file
    kind: source
    language: yaml
    save-as: whole-file.yaml
    description: The first line switches every rule off for the file.
    content: |
      # yamllint disable-file
      description: This sentence has many separate words, so this line is longer than eighty characters.
  - name: check-whole-file
    kind: command
    language: shell
    description: Nothing is reported for the file. Exits 0.
    content: '{{tool}} whole-file.yaml'
---
A directive is a YAML comment that starts with `#`, a space, and `yamllint`.
Use it to accept one known exception without changing the configuration:

```yaml
# yamllint disable-line rule:line-length
description: LONG LINE
```

- `# yamllint disable`: Switch rules off from this line on, until an enable.
- `# yamllint enable`: Switch rules on again from this line on.
- `# yamllint disable-line`: At the end of a line, that line. On its own line, the next line.
- `# yamllint disable-file`: Skip the whole file; it must be the first line.

Add `rule:ID` words to name rules:
`# yamllint disable rule:line-length rule:trailing-spaces`. Without any rule,
`disable` covers all rules, and `enable` without a rule switches every rule
on again. `enable rule:ID` switches back on only that rule.

A range (full file: [[#ranged]]), and a comment on its own line that covers
only the next line (full file: [[#single]]):

```yaml
# yamllint disable rule:line-length
description: LONG LINE
# yamllint enable rule:line-length
```

```yaml
# yamllint disable-line rule:line-length
description: LONG LINE
other: LONG LINE, STILL REPORTED
```

Prefer fixing the file. Use a directive for a line that must stay as it is,
and add a comment saying why.

## Details

- A directive works only in a real comment. Text that looks like one inside a
  quoted string or a block scalar (`|` or `>`) is ignored. To cover lines of
  a block scalar, put `disable` and `enable` comments around the whole key.
- `disable` covers its own line and the lines after it. `enable` takes effect
  on its own line, so that line and the lines after it are checked again.
- The spelling is exact: one space after `#`, one space between the words
  and `rule:` items. `#yamllint`, `#  yamllint disable`, and
  `# yamllint-disable` are plain comments, as in the Python tool.
- A rule id that does not exist is ignored without a message. Check the
  spelling (the rule names: [[rules]]).
- The `syntax` problem is not hidden by `disable`, `disable-line`, or
  `enable`; only `disable-file` skips it. A broken file can also lose
  directives after the point where the parser fails.
- `yamllint --fix` honors directives: a rule that a directive switches off
  for a line or a range is not fixed there (more in [[fixing]]).
