---
title: brackets
summary: Rule brackets. Forbids flow sequences, or limits the spaces inside them.
aliases:
  - flow-sequence
tags:
  - reference
  - rule
order: 21
see-also:
  - rules
  - configuration
  - directives
examples:
  - name: bad
    kind: source
    language: yaml
    save-as: spaced-brackets.yaml
    description: A flow sequence with spaces inside its brackets, and an empty one with a space.
    content: |
      ---
      ports: [ 80, 443 ]
      empty: [ ]
  - name: check-bad
    kind: command
    language: shell
    description: Lint the file. The problems are at 2:9, 2:17, and 3:9. Exits 1.
    content: '{{tool}} spaced-brackets.yaml'
    exit: 1
    expect: 'too many spaces inside brackets'
  - name: good
    kind: source
    language: yaml
    save-as: tight-brackets.yaml
    description: The same text with no space inside the brackets.
    content: |
      ---
      ports: [80, 443]
      empty: []
  - name: check-good
    kind: command
    language: shell
    description: Lint the corrected file. Exits 0 and prints nothing.
    content: '{{tool}} tight-brackets.yaml'
  - name: config-one
    kind: source
    language: yaml
    save-as: one-space.yaml
    description: A configuration that requires exactly one space inside the brackets. Save it as .yamllint.yaml to use it.
    content: |
      ---
      extends: default
      rules:
        brackets:
          min-spaces-inside: 1
          max-spaces-inside: 1
  - name: check-one
    kind: command
    language: shell
    description: With one space required, the first file passes. Exits 0.
    content: '{{tool}} -c one-space.yaml spaced-brackets.yaml'
  - name: check-one-bad
    kind: command
    language: shell
    description: With one space required, the file without spaces is reported. Exits 1.
    content: '{{tool}} -c one-space.yaml tight-brackets.yaml'
    exit: 1
    expect: 'too few spaces inside brackets'
  - name: config-forbid
    kind: source
    language: yaml
    save-as: forbid-brackets.yaml
    description: A configuration that forbids flow sequences. Save it as .yamllint.yaml to use it.
    content: |
      ---
      extends: default
      rules:
        brackets:
          forbid: true
  - name: check-forbid
    kind: command
    language: shell
    description: Every flow sequence is reported at the column after its opening bracket. Exits 1.
    content: '{{tool}} -c forbid-brackets.yaml tight-brackets.yaml'
    exit: 1
    expect: 'forbidden flow sequence'
---
Rule `brackets` checks flow sequences, the `[ ... ]` form of a list. It
counts the characters between the opening bracket and the first token inside,
and between the last token inside and the closing bracket. A sequence with
nothing inside is empty, and it has its own limits. The rule can also forbid
flow sequences altogether. It is an error in the `default` preset. The
`relaxed` preset makes it a warning and allows up to one space inside
(`max-spaces-inside: 1`).

**Reported as** `too many spaces inside brackets` at the last space, or `too few
spaces inside brackets` at the first token that is too close. For an empty
sequence the words are `too many spaces inside empty brackets` and `too few
spaces inside empty brackets`. A forbidden sequence is reported as `forbidden
flow sequence` at the column after its opening bracket, and its opening bracket
is then not checked for spaces. Nothing is reported when the bracket and its
neighbor are on different lines. Columns count characters (Unicode code
points).

**Fixable:** partial. `yamllint --fix` fixes the spaces inside the brackets. A
sequence that `forbid` rejects is not fixed; rewrite it as a block sequence. See
[[fixing]].

| Option | Default | Meaning |
| --- | --- | --- |
| `forbid` | `false` | `true` forbids every flow sequence, `non-empty` all but `[]`, `false` none. |
| `min-spaces-inside` | `0` | Fewest spaces inside the brackets. `-1` switches the check off. |
| `max-spaces-inside` | `0` | Most spaces inside the brackets. `-1` switches the check off. |
| `min-spaces-inside-empty` | `-1` | Fewest spaces in `[]`. `-1` uses `min-spaces-inside`. |
| `max-spaces-inside-empty` | `-1` | Most spaces in `[]`. `-1` uses `max-spaces-inside`. |

**Valid values.** `forbid` is `true`, `false` (unquoted), or the word
`non-empty`; anything else is an error (`option "forbid" must be true, false,
or non-empty`). The four limits are unquoted whole numbers from -1 to
2147483647. A number below -1, a fraction, a quoted number, or text is an error
(`option "min-spaces-inside" must be a whole number at least -1`). Option
names are case-sensitive, and an unknown name is an error. A configuration with
a bad option is rejected with its position, and nothing is linted.

A file with a syntax error is checked up to the error. The rule does not see
text that the YAML scanner could not read; fix the syntax problem first (see
[[syntax]]).

**Failing YAML** (from `bad`; the problems are at 2:9, 2:17, and 3:9):

```yaml
---
ports: [ 80, 443 ]
empty: [ ]
```

**Corrected YAML.** Remove the spaces inside the brackets (from `good`):

```yaml
---
ports: [80, 443]
empty: []
```

**How to fix.**

1. Run `yamllint --fix`, or remove the spaces after the opening bracket and
   before the closing bracket by hand.
2. If your files put one space inside the brackets, require it for the whole
   project (the configuration of `config-one`), or allow up to one:

```yaml
rules:
  brackets:
    max-spaces-inside: 1
```

3. If your files use block sequences only, forbid flow sequences (the
   configuration of `config-forbid`), or use `forbid: non-empty` to allow `[]`.
4. To skip the check for one line, put `# yamllint disable-line
   rule:brackets` on the line above it, or at its end. To skip the rule
   everywhere use `brackets: disable`.

See [[rules]], [[configuration]], and [[directives]].
