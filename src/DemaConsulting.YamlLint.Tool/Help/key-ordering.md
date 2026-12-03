---
title: key-ordering
summary: Rule key-ordering. Requires the keys of a mapping in alphabetical order.
aliases:
  - sorted-keys
  - key-order
tags:
  - reference
  - rule
order: 26
see-also:
  - rules
  - configuration
  - key-duplicates
examples:
  - name: bad
    kind: source
    language: yaml
    save-as: unsorted.yaml
    description: A mapping whose last key sorts before the key before it.
    content: |
      ---
      name: demo
      version: 1
      description: sample
  - name: config-on
    kind: source
    language: yaml
    save-as: sorted-keys.yaml
    description: A configuration that turns the rule on. Save it as .yamllint.yaml to use it.
    content: |
      ---
      extends: default
      rules:
        key-ordering: enable
  - name: check-bad
    kind: command
    language: shell
    description: Lint the file with that configuration. The problem is at 4:1. Exits 1.
    content: '{{tool}} -c sorted-keys.yaml unsorted.yaml'
    exit: 1
    expect: 'wrong ordering of key "description" in mapping'
  - name: good
    kind: source
    language: yaml
    save-as: sorted.yaml
    description: The same keys in alphabetical order.
    content: |
      ---
      description: sample
      name: demo
      version: 1
  - name: check-good
    kind: command
    language: shell
    description: Lint the corrected file with the same configuration. Exits 0 and prints nothing.
    content: '{{tool}} -c sorted-keys.yaml sorted.yaml'
  - name: config-ignore
    kind: source
    language: yaml
    save-as: ignore-name.yaml
    description: A configuration that leaves the keys that start with name out of the check.
    content: |
      ---
      extends: default
      rules:
        key-ordering:
          ignored-keys: ['^name']
  - name: leading
    kind: source
    language: yaml
    save-as: leading.yaml
    description: A mapping that starts with the key name, which sorts after the keys that follow it.
    content: |
      ---
      name: demo
      description: sample
      version: 1
  - name: check-ignore
    kind: command
    language: shell
    description: With the key name ignored the file passes. Exits 0.
    content: '{{tool}} -c ignore-name.yaml leading.yaml'
  - name: check-default
    kind: command
    language: shell
    description: The rule is off in the default preset, so the first file passes. Exits 0.
    content: '{{tool}} unsorted.yaml'
---
Rule `key-ordering` requires the keys of every mapping, in block or flow
style, to be in alphabetical order, so that a reader or a diff finds a key
quickly. A key is compared with the last key of its mapping that was in order;
a key that is out of order is reported and does not become the key that the
next key is compared with. The rule is off in the `default` and `relaxed`
presets: turn it on with the configuration of `config-on`.

Keys are compared by Unicode code point, so the order is case-sensitive and
not accent-friendly: `B` sorts before `a`, and `é` after `z`. Keys are
compared by value (`a` and `"a"` are the same key). A key that has an anchor
or a tag, an alias, or a collection is not checked, and the key-value pairs
inside a flow sequence are not a mapping and are not checked. The option
`locale` of yamllint is not supported.

**Reported as** `wrong ordering of key "name" in mapping` at the first
character of the key that is out of order. Columns count characters (Unicode
code points).

| Option | Default | Meaning |
| --- | --- | --- |
| `ignored-keys` | `[]` | A list of patterns. A key that a pattern matches anywhere is not checked. |

**Valid values.** `ignored-keys` is a list of text values, each a regular
expression (`.NET` syntax, which is like the syntax of Python for common
patterns); a value that is not a list of text, or a pattern that is not a
valid regular expression, is an error that names the option. Option names are
case-sensitive, and an unknown name is an error. A configuration with a bad
option is rejected with its position, and nothing is linted.

**Fixable:** unsafe. `yamllint --fix` leaves it, because putting the keys in
order changes the order of the entries of a mapping, which is data for a loader
that keeps it; `--fix` never changes data. Only
`yamllint --fix --unsafe-fixes` sorts the entries of a mapping and keeps each
comment with its entry; blank lines stay where they are. The order of the keys
is the one change that it makes to the loaded data. A mapping that cannot be
sorted without breaking an alias, which has to come after its anchor, is
refused. Review the result. See [[fixing]].

A file with a syntax error is checked up to the error. The rule does not see
text that the YAML scanner could not read; fix the syntax problem first (see
[[syntax]]).

**Failing YAML** (from `bad`; the problem is at line 4, column 1):

```yaml
---
name: demo
version: 1
description: sample
```

**Corrected YAML.** Put the keys in alphabetical order (from `good`):

```yaml
---
description: sample
name: demo
version: 1
```

**How to fix.** Run `yamllint --fix --unsafe-fixes` for what the Fixable line covers (review it). By hand:

1. Move the entries so that the keys are in alphabetical order, each with
   its comments.
2. If some keys must stay first, list them in `ignored-keys` (the
   configuration of `config-ignore`).
3. To skip one finding, write `# yamllint disable-line rule:key-ordering`
   above the line that is reported.

See [[rules]], [[configuration]], and [[key-duplicates]].
