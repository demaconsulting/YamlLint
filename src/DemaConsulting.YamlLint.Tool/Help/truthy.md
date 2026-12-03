---
title: truthy
summary: Rule truthy. Forbids plain yes, no, on, and off that load as booleans.
aliases:
  - booleans
  - truthy-values
tags:
  - reference
  - rule
order: 24
see-also:
  - rules
  - configuration
  - directives
  - octal-values
examples:
  - name: bad
    kind: source
    language: yaml
    save-as: truthy-bad.yaml
    description: A file that uses the words yes and On, which some YAML loaders read as booleans.
    content: |
      ---
      debug: yes
      mode: On
  - name: check-bad
    kind: command
    language: shell
    description: Lint it with --strict, as the rule is a warning. The problems are at 2:8 and at 3:7. Exits 2.
    content: '{{tool}} --strict truthy-bad.yaml'
    exit: 2
    expect: 'truthy value should be one of [false, true]'
  - name: good
    kind: source
    language: yaml
    save-as: truthy-good.yaml
    description: The same settings with the words true and false.
    content: |
      ---
      debug: true
      mode: true
  - name: check-good
    kind: command
    language: shell
    description: Lint the corrected file. Exits 0 and prints nothing.
    content: '{{tool}} --strict truthy-good.yaml'
  - name: workflow
    kind: source
    language: yaml
    save-as: workflow.yaml
    description: A workflow file whose key on is a trigger, not a boolean.
    content: |
      ---
      on:
        push:
          branches: [main]
  - name: check-workflow
    kind: command
    language: shell
    description: The key on is reported with the default options, at 2:1. Exits 2.
    content: '{{tool}} --strict workflow.yaml'
    exit: 2
    expect: 'truthy value should be one of [false, true]'
  - name: config-allow
    kind: source
    language: yaml
    save-as: allow-on.yaml
    description: A configuration that also allows the words on and off. Save it as .yamllint.yaml to use it.
    content: |
      ---
      extends: default
      rules:
        truthy:
          allowed-values: ['true', 'false', 'on', 'off']
  - name: check-allow
    kind: command
    language: shell
    description: With on allowed, the workflow passes. Exits 0.
    content: '{{tool}} --strict -c allow-on.yaml workflow.yaml'
---
Rule `truthy` checks the plain words that a YAML 1.1 loader reads as a boolean:
`yes`, `no`, `on`, and `off`, and `true` and `false`, each in lower case,
with a first capital, and in upper case. A file that is meant to hold the text
`no` (a country code) or the key `on` silently holds `false` or `true` after
loading, and `{y: 1, yes: 2, on: 3, true: 4}` loses entries. By default only
`true` and `false` are allowed. It is a warning in the `default` preset and
off in the `relaxed` preset.

Only plain scalars are checked. A quoted scalar (`'yes'`, `"no"`) and a block
scalar are text. A scalar after a tag (`!!str yes`, `!!bool on`) has an
explicit type and is not checked. A scalar that has an anchor (`&a yes`) is
checked. A document that starts with the directive `%YAML 1.2` reads only the
spellings of `true` and `false` as booleans, so only those are checked in it;
the directive stops at a `...` marker.

**Reported as** `truthy value should be one of [false, true]` at the first
character of the word, where the list is the allowed values in alphabetical
order. Columns count characters (Unicode code points).

| Option | Default | Meaning |
| --- | --- | --- |
| `allowed-values` | `['true', 'false']` | The words that are not reported. |
| `check-keys` | `true` | `false` does not check the keys of mappings, only the values. |

**Valid values.** `allowed-values` is a list. Each item must be one of the
18 words `YES`, `Yes`, `yes`, `NO`, `No`, `no`, `TRUE`, `True`, `true`,
`FALSE`, `False`, `false`, `ON`, `On`, `on`, `OFF`, `Off`, and `off`; quote
the items (`'on'`, `'true'`) so that a YAML loader reads text: as in the
Python tool, an unquoted `[on, off]` or `[true, false]` is an error that asks
you to quote the item, because YAML 1.1 reads those words as booleans. An item
that is not one of the 18 words, or a value that is not a list, is an error. `check-keys` is
`true` or `false`, unquoted. Option names are case-sensitive, and an unknown
name is an error. A configuration with a bad option is rejected with its
position, and nothing is linted.

**Fixable:** unsafe. `yamllint --fix` leaves it, because rewriting `yes` as
`true` changes the value for a YAML 1.2 loader, which reads `yes` as text and
`true` as a boolean; `--fix` never changes a value. Only
`yamllint --fix --unsafe-fixes` writes the first allowed word that has the
same meaning as the word it replaces for yamllint's YAML 1.1 loader: `yes`,
`On`, and `off` become `true`, `true`, and `false` with the default options.
When no allowed word has that meaning, as with `allowed-values: []`, it writes
the tagged `!!bool true` or `!!bool false`. Review the result. See [[fixing]].

A file with a syntax error is checked up to the error. The rule does not see
text that the YAML scanner could not read; fix the syntax problem first (see
[[syntax]]).

**Failing YAML** (from `bad`; the problems are at line 2, column 8 and at
line 3, column 7):

```yaml
---
debug: yes
mode: On
```

**Corrected YAML.** Write the booleans as `true` and `false` (from `good`):

```yaml
---
debug: true
mode: true
```

**How to fix.** Run `yamllint --fix --unsafe-fixes` for what the Fixable line covers (review it). By hand:

1. If you meant a boolean, write `true` or `false`. If you meant text, quote
   it: `country: 'no'`.
2. If a file needs other words, such as the key `on` of a workflow, allow them
   for the whole project (the configuration of `config-allow`):

```yaml
rules:
  truthy:
    allowed-values: ['true', 'false', 'on', 'off']
```

3. To skip the check for the keys of mappings, set `check-keys: false`. To
   skip it for one line, put `# yamllint disable-line rule:truthy` on the
   line above it, or at its end. To skip the rule everywhere use
   `truthy: disable`.

See [[rules]], [[configuration]], and [[directives]].
