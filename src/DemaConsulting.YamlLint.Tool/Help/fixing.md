---
title: fixing
summary: Fix the reported problems with --fix, preview them with --dry-run.
aliases:
  - fix
  - autofix
tags:
  - tutorial
  - reference
order: 9
see-also:
  - migration
  - new-lines
  - rules
  - command-line
  - output-formats
  - directives
  - configuration
  - self-validation
examples:
  - name: messy
    kind: source
    language: yaml
    save-as: messy.yaml
    description: A file with five problems, which a fix repairs. Line 7 has 98 characters.
    content: |
      name: demo
      items:
        - one
        -   two
      settings: {a: 1,  b: 2}
      #comment
      description: This sentence has many separate words, so this line is longer than eighty characters.
  - name: lint-before
    kind: command
    language: shell
    description: Lint the file first. Five problems, and exit code 1.
    content: '{{tool}} messy.yaml'
    exit: 1
    expect: '5 problems: 3 errors, 2 warnings in 1 file'
  - name: dry-run
    kind: command
    language: shell
    description: Preview the fix. It prints a unified diff, writes nothing, and exits 1 because the file would change.
    content: '{{tool}} --fix --dry-run messy.yaml'
    exit: 1
    expect: 'would fix 5 problems (commas 1, comments 1, document-start 1, hyphens 1, line-length 1)'
  - name: apply
    kind: command
    language: shell
    description: Fix the file. It prints one line for the file and a total, and exits 0 because nothing remains.
    content: '{{tool}} --fix messy.yaml'
    expect: 'Fixed 5 problems in 1 file.'
  - name: lint-after
    kind: command
    language: shell
    description: Lint the fixed file. It prints nothing and exits 0.
    content: '{{tool}} messy.yaml'
---
`yamllint --fix` repairs the formatting problems that a lint run reports, in
the files themselves; without it no file changes. Preview the change first:

```shell
{{tool}} --fix --dry-run messy.yaml
{{tool}} --fix messy.yaml
```

The first command prints a diff and writes nothing; the second repairs the
file, and a lint run then prints nothing and exits 0 (the file with five
problems: [[#messy]]).

## What the tool promises

- It fixes formatting and never changes a value: the loaded data must be
  identical after every pass under YAML 1.1 (`yes` is a boolean) and YAML 1.2
  (`yes` is text), or the fix is refused (`not fixed`).
- It keeps how values are written (a block scalar stays one) and adds no
  problem; a line it leaves gets a `not fixed (RULE): REASON` note (more in
  [[fixing/long-lines]]).
- `truthy`, `octal-values`, `float-values`, and `key-ordering` change how a
  value is written or the key order, so they run only with --unsafe-fixes.
  `key-duplicates` is never fixed: every fix deletes data.
- A file with a syntax error is never changed.
- Encoding, byte order mark, and line endings are kept, except that the fix
  of `new-lines` converts them to its type (more in [[new-lines]]). A file is
  written atomically.
- Disabled rules, directives, `ignore` patterns, and options are honored.

## How it works

The tool lints, applies the fixes that do not overlap, checks the data, and
lints again, until no fix is left or 10 passes are done. Exit codes follow
the problems that remain.

--fix --unsafe-fixes also runs those four rules, each within what it
declares, and folds quoted text with line breaks; review the result. Without
it the report says
`N problems can also be fixed with --unsafe-fixes`.

--fix --dry-run prints `would fix` and a unified diff, and exits 1 when a
file would change. --dry-run and --unsafe-fixes need --fix.
