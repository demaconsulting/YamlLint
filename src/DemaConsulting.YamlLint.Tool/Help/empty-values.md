---
title: empty-values
summary: Rule empty-values. Forbids mapping values and entries with no content.
aliases:
  - empty
  - null-values
tags:
  - reference
  - rule
order: 27
see-also:
  - rules
  - configuration
  - directives
  - hyphens
examples:
  - name: config-on
    kind: source
    language: yaml
    save-as: empty-on.yaml
    description: A configuration that turns the rule on, which the default preset leaves off. Save it as .yamllint.yaml to use it.
    content: |
      ---
      extends: default
      rules:
        empty-values: enable
  - name: bad
    kind: source
    language: yaml
    save-as: empty-bad.yaml
    description: A key with no value, a sequence entry with no content, and a flow mapping with an empty value.
    content: |
      ---
      name:
      items:
        -
        - a
      point: {x: 1, y:}
  - name: check-bad
    kind: command
    language: shell
    description: Lint it with the rule on. The problems are at 2:6, at 4:4, and at 6:17. Exits 1.
    content: '{{tool}} -c empty-on.yaml empty-bad.yaml'
    exit: 1
    expect: 'empty value in block mapping'
  - name: good
    kind: source
    language: yaml
    save-as: empty-good.yaml
    description: The same text with an explicit null in each place.
    content: |
      ---
      name: null
      items:
        - null
        - a
      point: {x: 1, y: null}
  - name: check-good
    kind: command
    language: shell
    description: Lint the corrected file. Exits 0 and prints nothing.
    content: '{{tool}} -c empty-on.yaml empty-good.yaml'
  - name: config-flow
    kind: source
    language: yaml
    save-as: empty-block-only.yaml
    description: A configuration that checks only the block mappings. Save it as .yamllint.yaml to use it.
    content: |
      ---
      extends: default
      rules:
        empty-values:
          forbid-in-flow-mappings: false
          forbid-in-block-sequences: false
  - name: check-flow
    kind: command
    language: shell
    description: Only the key with no value is reported. Exits 1.
    content: '{{tool}} -c empty-block-only.yaml empty-bad.yaml'
    exit: 1
    expect: 'empty value in block mapping'
---
Rule `empty-values` forbids nodes that have no content, which YAML loads as
`null`: a key with nothing after the colon, a flow mapping entry with nothing
after the colon, and a hyphen with nothing after it. A key that is followed by
an indented block has content and passes, and so does an explicit `null` or
`~`. A value that has only an anchor or a tag (`key: !!null`) is not empty.
The rule is off in the `default` and `relaxed` presets; turn it on with
`empty-values: enable`.

A common cause is a mistake in indentation: the key
`some-mapping:` followed by an entry that is not indented is an empty
value, and the entry belongs to the parent mapping.

**Reported as** `empty value in block mapping`, `empty value in flow mapping`,
or `empty value in block sequence`, on the line of the colon or hyphen, at the
column just after it. Columns count characters (Unicode code points).

| Option | Default | Meaning |
| --- | --- | --- |
| `forbid-in-block-mappings` | `true` | Reports `key:` with no value in a block mapping. |
| `forbid-in-flow-mappings` | `true` | Reports `{key:}` and `{key: , other: 1}` in a flow mapping. |
| `forbid-in-block-sequences` | `true` | Reports a hyphen with no content in a block sequence. |

**Valid values.** All options are `true` or `false`, unquoted; a quoted word,
a number, or a list is an error (`option "forbid-in-block-mappings" must be
true or false`). Option names are case-sensitive, and an unknown name is an
error. A configuration with a bad option is rejected with its position, and
nothing is linted.

**Fixable:** partial. `yamllint --fix` writes a space and the word `null` right
after the colon or hyphen, which keeps the value and the rest of the line,
including a comment. The empty value of `{key:}` is not fixed, because the
colon is read as a part of the key; write a space before the closing brace
first. See [[fixing]].

A file with a syntax error is checked up to the error. The rule does not see
text that the YAML scanner could not read; fix the syntax problem first (see
[[syntax]]).

**Failing YAML** (from `bad`; the problems are at line 2, column 6, at line 4,
column 4, and at line 6, column 17):

```yaml
---
name:
items:
  -
  - a
point: {x: 1, y:}
```

**Corrected YAML.** Write `null` where a value is meant to be empty (from
`good`):

```yaml
---
name: null
items:
  - null
  - a
point: {x: 1, y: null}
```

**How to fix.** Run `yamllint --fix` for what the Fixable line above covers. To fix it by hand:

1. If the value is meant to be empty, write `null` (or `~`).
2. If the value is on the next lines, indent it more than the key.
3. To allow empty values in some places, set the matching option to `false`
   (the configuration of `config-flow`). To skip the check for one line, put
   `# yamllint disable-line rule:empty-values` on the line above it, or at its
   end. To skip the rule everywhere use `empty-values: disable`.

See [[rules]], [[configuration]], and [[directives]].
