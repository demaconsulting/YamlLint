---
title: indentation
summary: Rule indentation. Requires consistent indentation of nested content.
aliases:
  - indent
tags:
  - reference
  - rule
order: 24
see-also:
  - rules
  - configuration
  - directives
examples:
  - name: bad
    kind: source
    language: yaml
    save-as: wrong-indent.yaml
    description: A list under a key that is indented by 5 spaces where the file uses 2 per level.
    content: |
      ---
      server:
        host: example.org
        ports:
           - 80
  - name: check-bad
    kind: command
    language: shell
    description: Lint the file. The problem is at 5:6. Exits 1.
    content: '{{tool}} wrong-indent.yaml'
    exit: 1
    expect: 'wrong indentation: expected 4 but found 5'
  - name: good
    kind: source
    language: yaml
    save-as: right-indent.yaml
    description: The same text with the list indented by 2 spaces below its key.
    content: |
      ---
      server:
        host: example.org
        ports:
          - 80
  - name: check-good
    kind: command
    language: shell
    description: Lint the corrected file. Exits 0 and prints nothing.
    content: '{{tool}} right-indent.yaml'
  - name: flat
    kind: source
    language: yaml
    save-as: flat-list.yaml
    description: A list under a key whose hyphens are not indented, a style that many projects use.
    content: |
      ---
      ports:
      - 80
      - 443
  - name: check-flat
    kind: command
    language: shell
    description: The default options require an indented list. Exits 1.
    content: '{{tool}} flat-list.yaml'
    exit: 1
    expect: 'wrong indentation: expected at least 1'
  - name: config-flat
    kind: source
    language: yaml
    save-as: allow-flat.yaml
    description: A configuration that accepts a list with or without indentation. Save it as .yamllint.yaml to use it.
    content: |
      ---
      extends: default
      rules:
        indentation:
          spaces: 2
          indent-sequences: whatever
  - name: check-config-flat
    kind: command
    language: shell
    description: With either style allowed, the flat list passes. Exits 0.
    content: '{{tool}} -c allow-flat.yaml flat-list.yaml'
---
Rule `indentation` compares the first thing on every line (a key, a hyphen, a
value, or a bracket) with the indentation that its parent requires. Nested
content has to be indented by the same number of spaces at every level, the
closing bracket of a flow collection that starts on one line and ends on
another has to be at the indentation of the line that opened it, and the lines
inside it are indented one level. Comments are not checked (see
[[comments-indentation]]). It is an error in the `default` preset, and a
warning in the `relaxed` preset, which also accepts both styles of list
indentation.

**Reported as** `wrong indentation: expected N but found M` at the first
character of the line, where `N` and `M` are numbers of spaces. When nothing can
be right yet, for example a list under a key that is not indented before the
file has shown how far it indents anything, the message is `wrong indentation:
expected at least N`. Columns count characters (Unicode code points).

**Fixable:** partial. `yamllint --fix` re-indents the lines to the indentation that
the rule expects, and moves what belongs to a line with it: the lines nested under
it, the lines of a scalar that spans lines, a block scalar (which keeps the
relative indentation of its lines), and the comments around it. With
`check-multi-line-strings` a line of a block scalar that is indented differently
from the first line of the scalar is not fixed, because that indentation is part of
the text; it is reported as not fixed. See [[fixing]].

Each option is a `name`, then its default, then its meaning:

- `spaces` (default `consistent`): the spaces of each level, a whole number
  from 1, or `consistent` to take it from the first nested level of the file.
- `indent-sequences` (default `true`): `true` requires a list that is the
  value of a key to be indented, `false` forbids it, `whatever` accepts both,
  and `consistent` accepts both, but the first list of the file decides for
  the others.
- `check-multi-line-strings` (default `false`): `true` also checks the
  continuation lines of scalars that span lines (plain, quoted, literal `|`,
  and folded `>`).

**Valid values.** `spaces` is an unquoted whole number from 1 or the word
`consistent`; `indent-sequences` is `true`, `false`, `whatever`, or
`consistent` (the first two are unquoted); `check-multi-line-strings` is `true`
or `false`. Anything else is an error (`option "spaces" must be a whole number
of at least 1 or consistent`). Option names are case-sensitive, and an
unknown name is an error. A configuration with a bad option is rejected with
its position, and nothing is linted.

A file with a syntax error is checked up to the error. The rule does not see
text that the YAML scanner could not read; fix the syntax problem first (see
[[syntax]]).

**Failing YAML** (from `bad`; the problem is at line 5, column 6):

```yaml
---
server:
  host: example.org
  ports:
     - 80
```

**Corrected YAML.** Indent the list by the same 2 spaces as the other levels
(from `good`):

```yaml
---
server:
  host: example.org
  ports:
    - 80
```

**How to fix.**

1. Run `yamllint --fix`, or change the indentation of the line to the number in
   the message, `expected N`.
2. If the file does not indent lists below their keys, set `indent-sequences:
   whatever` (or `false`) as in `config-flat`:

```yaml
rules:
  indentation:
    spaces: 2
    indent-sequences: whatever
```

3. To skip the check for one line, put `# yamllint disable-line
   rule:indentation` on the line above it, or at its end. To skip the rule
   everywhere use `indentation: disable`.

See [[rules]], [[configuration]], and [[directives]].
