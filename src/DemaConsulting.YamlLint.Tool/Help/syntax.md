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
`helpCommand` `yamllint help syntax`, which prints this card. The tool reads
YAML as Python yamllint does (YAML 1.1 rules of PyYAML), so it also reports
text that the newer YAML 1.2 allows but PyYAML rejects, such as a tab between
tokens or a bare document after `...` (the usual causes are under How to fix).

## Reported as

`syntax error: REASON` at the position where the parser gave up, as in:

```text
4:2  error  syntax error: while parsing a block mapping, did not find expected key  (syntax)
```

The key `c` of this file is indented one space, which fits no block above it
(full file: [[#bad]]):

```yaml
---
a:
  b: 1
 c: 2
```

The reason is the one the YAML parser gives, in lower case and without a
final period. Typical ones are:

```text
while parsing a block mapping, did not find expected key
while scanning a quoted scalar, found unexpected end of stream
while parsing a flow mapping, did not find expected ',' or '}'
could not find the end of the flow collection that starts at line 1, column 4
```

They mean, in order: bad indentation, a missing closing quote, a missing
brace, and a `[` or `{` that is never closed.

The position is where the parser noticed the problem, which can be after the
real mistake. For a tab used as indentation the position is the start of the
line (column 1).

## How to fix

Fixable: no. Syntax errors are never fixed: `yamllint --fix` does not change
a file that has one, because it cannot tell what you meant. Fix the syntax by
hand first; the other problems of the file can be fixed afterwards (more in
[[fixing]]). The corrected file aligns `c` with `b` (full file: [[#good]]):

```yaml
---
a:
  b: 1
  c: 2
```

By usual cause:

- Wrong indentation: Make sibling keys start in the same column and children
  exactly one level deeper. Use spaces, never tabs.
- Tab characters: Replace tabs with spaces. Like Python yamllint, the tool
  rejects a tab wherever a token can start: in the indentation, after a `:`,
  `-`, or `,`, after a value (`a: 1<tab>`), inside a plain value, and before
  a `#` comment, as in `a:<tab>1` or `[ots]<tab>`. A tab inside a quoted
  string, inside the text of a block scalar, or inside a comment is fine. The
  position is the tab: `found character '\t' that cannot start any token`.
- Document markers: A document after a `...` end marker needs its own `---`
  start marker (`expected '<document start>', but found '<block mapping start>'`),
  and `...` cannot be the first thing in a file
  (`expected the node content, but found '<document end>'`).
- Colons and keys: A colon needs a key before it on the same line:
  `: value` (an empty key), `{"a"` and `: b}` on separate lines, `[a, :b]`,
  and `{x: :x}` are errors (`expected <block end>, but found ':'` in a block
  mapping, `expected the node content, but found ':'` or
  `expected ',' or '}', but got ':'` in a flow collection). So are a `?` in
  the middle of a plain value in a flow collection (`[a?b]`) and two values in
  one flow entry (`[a, [b] c]`).
- Anchor names: An anchor or alias name has only letters, digits, hyphens,
  and underscores: `&a.b` and `*é` are errors
  (`expected alphabetic or numeric character, but found '.'`).
- Directives: A `%YAML` directive is `%YAML 1.1` and nothing else but a
  comment, and a directive name is followed by a space, not a tab.
- Unclosed `[`, `{`, or quote: Add the closing character, or quote the value.
- A quoted string that continues on a line indented too little: The
  continuation lines of a multi-line double-quoted string must be indented
  more than the key that owns it
  (`continuation line of a quoted scalar must be indented more than its key`).
  Python yamllint accepts this, YAML 1.2 does not; indent the lines further or
  use a block scalar (more in [[migration]]).
- Missing space after `:` or `-`: Write `key: value` and `- item`.
- A value with `: ` or ` #` in it: Quote it, as in `title: "Note: this"`.

## Details

Rules that read lines (`trailing-spaces`, `line-length`,
`new-line-at-end-of-file`, `new-lines`, `empty-lines`) still report on a file
with a syntax problem. The rules that read the YAML tokens (`document-start`,
`document-end`) report on the text before the error. Fix the syntax problem
first, then run again, because later rules may find new things in the
corrected file. When a rule would report at the very position of the syntax
problem, the syntax problem takes its place: the first such finding is
dropped.

A syntax problem is not hidden by `disable`, `disable-line`, `enable`, or a
per-rule `ignore`. Only `# yamllint disable-file` on line 1 skips the file
(example: [[#skipped]]), together with the file `ignore` list of the
configuration. Prefer to fix the file.
