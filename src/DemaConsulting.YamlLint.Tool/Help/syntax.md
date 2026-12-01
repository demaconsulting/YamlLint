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
      ---
      a:
        b: 1
       c: 2
  - name: check-bad
    kind: command
    language: shell
    description: Lint it. The problem is at line 4, column 2. Exits 1.
    content: '{{tool}} broken.yaml'
    exit: 1
    expect: 'syntax error: while parsing a block mapping, did not find expected key'
  - name: good
    kind: source
    language: yaml
    save-as: fixed.yaml
    description: The key c is aligned with b.
    content: |
      ---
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
turn it off in the configuration (`syntax: disable` under `rules:` is an
unknown-rule error). The JSON report gives `"rule": "syntax"` and the
`helpCommand` `yamllint help syntax`, which prints this card.

**Reported as** `syntax error: <why the parser stopped>` at the position where
the parser gave up, as in `4:2  error  syntax error: while parsing a block
mapping, did not find expected key  (syntax)`. The reason is the one the YAML
parser gives, in lower case and without a final period; typical ones are
`while parsing a block mapping, did not find expected key` (bad indentation),
`while scanning a quoted scalar, found unexpected end of stream` (a missing
closing quote), `while parsing a flow mapping, did not find expected ',' or
'}'` (a missing brace), and `could not find the end of the flow collection
that starts at line 1, column 4` (a `[` or `{` that is never closed). The
position is where the parser noticed the problem, which can be after the real
mistake. For a tab used as indentation the position is the start of the line
(column 1).

**Fixable:** no. Syntax errors are never fixed: `yamllint --fix` does not
change a file that has one, because it cannot tell what you meant. Fix the
syntax by hand first; the other problems of the file can be fixed afterwards.
See [[fixing]].

**Line rules still run.** Rules that read lines (`trailing-spaces`,
`line-length`, `new-line-at-end-of-file`, `new-lines`, `empty-lines`) still
report on a file with a syntax problem. The rules that read the YAML tokens
(`document-start`, `document-end`) report on the text before the error. Fix
the syntax problem first, then run again, because later rules may find new
things in the corrected file. When a rule would report at the very position of
the syntax problem, the syntax problem takes its place: the first such finding
is dropped.

**Failing YAML** (from `bad`):

```yaml
---
a:
  b: 1
 c: 2
```

**Corrected YAML** (from `good`):

```yaml
---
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
