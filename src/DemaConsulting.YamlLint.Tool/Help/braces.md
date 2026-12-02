---
title: braces
summary: Rule braces. Forbids flow mappings, or limits the spaces inside the braces.
aliases:
  - flow-mapping
tags:
  - reference
  - rule
order: 20
see-also:
  - rules
  - configuration
  - directives
examples:
  - name: bad
    kind: source
    language: yaml
    save-as: spaced-braces.yaml
    description: A flow mapping with spaces inside its braces, and an empty one with a space.
    content: |
      ---
      point: { x: 1, y: 2 }
      empty: { }
  - name: check-bad
    kind: command
    language: shell
    description: Lint the file. The problems are at 2:9, 2:20, and 3:9. Exits 1.
    content: '{{tool}} spaced-braces.yaml'
    exit: 1
    expect: 'too many spaces inside braces'
  - name: good
    kind: source
    language: yaml
    save-as: tight-braces.yaml
    description: The same text with no space inside the braces.
    content: |
      ---
      point: {x: 1, y: 2}
      empty: {}
  - name: check-good
    kind: command
    language: shell
    description: Lint the corrected file. Exits 0 and prints nothing.
    content: '{{tool}} tight-braces.yaml'
  - name: config-one
    kind: source
    language: yaml
    save-as: one-space.yaml
    description: A configuration that requires exactly one space inside the braces. Save it as .yamllint.yaml to use it.
    content: |
      ---
      extends: default
      rules:
        braces:
          min-spaces-inside: 1
          max-spaces-inside: 1
  - name: check-one
    kind: command
    language: shell
    description: With one space required, the first file passes. Exits 0.
    content: '{{tool}} -c one-space.yaml spaced-braces.yaml'
  - name: check-one-bad
    kind: command
    language: shell
    description: With one space required, the file without spaces is reported. Exits 1.
    content: '{{tool}} -c one-space.yaml tight-braces.yaml'
    exit: 1
    expect: 'too few spaces inside braces'
  - name: config-forbid
    kind: source
    language: yaml
    save-as: forbid-braces.yaml
    description: A configuration that forbids flow mappings. Save it as .yamllint.yaml to use it.
    content: |
      ---
      extends: default
      rules:
        braces:
          forbid: true
  - name: check-forbid
    kind: command
    language: shell
    description: Every flow mapping is reported at the column after its opening brace. Exits 1.
    content: '{{tool}} -c forbid-braces.yaml tight-braces.yaml'
    exit: 1
    expect: 'forbidden flow mapping'
---
Rule `braces` checks flow mappings, the `{ ... }` form of a mapping. It
counts the characters between the opening brace and the first token inside,
and between the last token inside and the closing brace. A mapping with
nothing inside is empty, and it has its own limits. The rule can also forbid
flow mappings altogether. It is an error in the `default` preset. The `relaxed`
preset makes it a warning and allows up to one space inside (`max-spaces-inside:
1`).

**Reported as** `too many spaces inside braces` at the last space, or `too few
spaces inside braces` at the first token that is too close. For an empty
mapping the words are `too many spaces inside empty braces` and `too few spaces
inside empty braces`. A forbidden mapping is reported as `forbidden flow
mapping` at the column after its opening brace, and its opening brace is then
not checked for spaces. Nothing is reported when the brace and its neighbor are
on different lines. Columns count characters (Unicode code points).

**Fixable:** partial. `yamllint --fix` fixes the spaces inside the braces. A
mapping that `forbid` rejects is not fixed; rewrite it as a block mapping. See
[[fixing]].

| Option | Default | Meaning |
| --- | --- | --- |
| `forbid` | `false` | `true` forbids every flow mapping, `non-empty` all but `{}`, `false` none. |
| `min-spaces-inside` | `0` | Fewest spaces inside the braces. `-1` switches the check off. |
| `max-spaces-inside` | `0` | Most spaces inside the braces. `-1` switches the check off. |
| `min-spaces-inside-empty` | `-1` | Fewest spaces in `{}`. `-1` uses `min-spaces-inside`. |
| `max-spaces-inside-empty` | `-1` | Most spaces in `{}`. `-1` uses `max-spaces-inside`. |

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

**Failing YAML** (from `bad`; the problems are at 2:9, 2:20, and 3:9):

```yaml
---
point: { x: 1, y: 2 }
empty: { }
```

**Corrected YAML.** Remove the spaces inside the braces (from `good`):

```yaml
---
point: {x: 1, y: 2}
empty: {}
```

**How to fix.**

1. Run `yamllint --fix`, or remove the spaces after the opening brace and
   before the closing brace by hand.
2. If your files put one space inside the braces, require it for the whole
   project (the configuration of `config-one`), or allow up to one:

```yaml
rules:
  braces:
    max-spaces-inside: 1
```

3. If your files use block mappings only, forbid flow mappings (the
   configuration of `config-forbid`), or use `forbid: non-empty` to allow `{}`.
4. To skip the check for one line, put `# yamllint disable-line
   rule:braces` on the line above it, or at its end. To skip the rule
   everywhere use `braces: disable`.

See [[rules]], [[configuration]], and [[directives]].
