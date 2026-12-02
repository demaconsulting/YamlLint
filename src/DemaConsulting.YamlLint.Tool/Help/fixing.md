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
`yamllint --fix` repairs the problems that a lint run reports, in the files
themselves. Without `--fix` the tool changes no file. The file from
[[#messy]]
has five problems, which
[[#lint-before]]
lists. The command from
[[#dry-run]]
previews the change as a diff and writes nothing, the command from
[[#apply]]
repairs the file, and
[[#lint-after]]
prints nothing and exits 0.

**What the tool promises.**

- It never changes what the YAML loads to. It loads YAML as yamllint does
  (YAML 1.1: `yes` and `true` are the same value), and after every pass it
  compares the data of the fixed text with the data before. A fix that would
  change the data is refused and reported as `not fixed`.
- A file with a syntax error is never changed; fix the syntax first.
- Encoding, byte order mark, and line endings are kept. A file is written
  atomically, and only when its text changed.
- A disabled rule, a directive (see [[directives]]), an `ignore` pattern, and
  the options of each rule are honored.

**How it works.** The tool lints, applies the fixes that do not overlap,
checks the data, and lints the result again, until no fix is left or 10 passes
are done. Each changed file prints `file: fixed N problems (rule count, ...)`,
then `Fixed N problems in M files.` The problems that remain are reported as in a
lint run.

**Dry run.** `--fix --dry-run` prints `would fix` and a unified diff for each
file that would change, then `Would fix N problems in M files.` It exits 1 when
a file would change, so CI can fail a build whose files are not fixed.
`--dry-run` needs `--fix`, and `--fix` cannot be used with `--list-files`.

**Exit codes** follow the problems that remain, as in a lint run: 1 for an
error or a failed file, 2 for warnings only with `--strict`, otherwise 0.

**More.** [[fixing/rules]] tells which rules are fixed and what is left,
[[fixing/long-lines]] how `line-length` is fixed, and [[fixing/json]] the JSON
fields.
