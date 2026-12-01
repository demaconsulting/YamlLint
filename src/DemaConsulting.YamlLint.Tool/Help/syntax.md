---
title: syntax
summary: The syntax problem. YAML that cannot be parsed, and how to fix it.
aliases:
  - parse-errors
  - syntax-error
tags:
  - reference
  - rule
order: 7
see-also:
  - rules
  - directives
  - output-formats
examples:
  - name: bad
    kind: source
    language: yaml
    save-as: broken.yaml
    description: The key c is indented one space, which fits no block above it.
    content: |
      a:
        b: 1
       c: 2
  - name: check-bad
    kind: command
    language: shell
    description: Lint it. The problem is at line 3, column 2. Exits 1.
    content: '{{tool}} broken.yaml'
    exit: 1
    expect: '(syntax)'
  - name: good
    kind: source
    language: yaml
    save-as: fixed.yaml
    description: The key c is aligned with b.
    content: |
      a:
        b: 1
        c: 2
  - name: check-good
    kind: command
    language: shell
    description: Lint the corrected file. Exits 0 and prints nothing.
    content: '{{tool}} fixed.yaml'
  - name: skipped
    kind: source
    language: yaml
    save-as: skipped.yaml
    description: A broken file that starts with the disable-file directive.
    content: |
      # yamllint disable-file
      a:
        b: 1
       c: 2
  - name: check-skipped
    kind: command
    language: shell
    description: The directive hides the syntax problem. Exits 0.
    content: '{{tool}} skipped.yaml'
---
The pseudo rule `syntax` reports YAML that the parser rejects. It is not in
the list of the 23 rules: it is always on, always an error, and you cannot
turn it off in the configuration.

**Reported as** `syntax error: <what the parser says>` at the position where
the parser gave up, as in `3:2  error  syntax error: While parsing a block
mapping, did not find expected key.  (syntax)`. The position is where the
parser noticed the problem, which can be after the real mistake. For a tab
used as indentation the position is the start of the line (column 1).

**Line rules still run.** Rules that read lines (`trailing-spaces`,
`line-length`, `new-line-at-end-of-file`, `new-lines`, `empty-lines`) still
report on a file with a syntax problem. Fix the syntax problem first, then
run again, because later rules may find new things in the corrected file.

**Failing YAML** (from `bad`):

```yaml
a:
  b: 1
 c: 2
```

**Corrected YAML** (from `good`):

```yaml
a:
  b: 1
  c: 2
```

**How to fix, by usual cause.**

- *Wrong indentation.* Make sibling keys start in the same column and
  children exactly one level deeper. Use spaces, never tabs.
- *Tab characters.* Replace tabs in indentation with spaces.
- *Unclosed `[`, `{`, or quote.* Add the closing character, or quote the value.
- *Missing space after `:` or `-`.* Write `key: value` and `- item`.
- *A value with `: ` or ` #` in it.* Quote it, as in `title: "Note: this"`.

**Hiding it.** A syntax problem is not hidden by `disable`, `disable-line`,
`enable`, or a per-rule `ignore`. Only `# yamllint disable-file` on line 1
skips the file (the `skipped` example), together with the file `ignore` list
of the configuration. Prefer to fix the file. See [[rules]], [[directives]],
and [[output-formats]].
