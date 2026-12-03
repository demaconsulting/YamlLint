---
title: octal-values
summary: Rule octal-values. Forbids numbers such as 010 and 0o10 read as octal.
aliases:
  - octal
tags:
  - reference
  - rule
order: 25
see-also:
  - rules
  - configuration
  - directives
  - float-values
examples:
  - name: config-on
    kind: source
    language: yaml
    save-as: octal-on.yaml
    description: A configuration that turns the rule on, which the default preset leaves off. Save it as .yamllint.yaml to use it.
    content: |
      ---
      extends: default
      rules:
        octal-values: enable
  - name: bad
    kind: source
    language: yaml
    save-as: octal-bad.yaml
    description: A file with a city code that starts with 0, and a mode in the octal form of YAML 1.2.
    content: |
      ---
      city-code: 010
      mode: 0o10
  - name: check-bad
    kind: command
    language: shell
    description: Lint it with the rule on. The problems are at 2:15 and at 3:11. Exits 1.
    content: '{{tool}} -c octal-on.yaml octal-bad.yaml'
    exit: 1
    expect: 'forbidden implicit octal value "010"'
  - name: good
    kind: source
    language: yaml
    save-as: octal-good.yaml
    description: The same values as text.
    content: |
      ---
      city-code: '010'
      mode: '0o10'
  - name: check-good
    kind: command
    language: shell
    description: Lint the corrected file. Exits 0 and prints nothing.
    content: '{{tool}} -c octal-on.yaml octal-good.yaml'
  - name: config-implicit
    kind: source
    language: yaml
    save-as: octal-implicit.yaml
    description: A configuration that forbids only the numbers that start with 0. Save it as .yamllint.yaml to use it.
    content: |
      ---
      extends: default
      rules:
        octal-values:
          forbid-explicit-octal: false
  - name: check-implicit
    kind: command
    language: shell
    description: Only the number 010 is reported. Exits 1.
    content: '{{tool}} -c octal-implicit.yaml octal-bad.yaml'
    exit: 1
    expect: 'forbidden implicit octal value "010"'
---
Rule `octal-values` checks the plain numbers that a YAML loader may read as an
octal number. In YAML 1.1 a number that starts with `0` and has only the digits
0 to 7 is octal, so the city code `010` loads as `8`; in YAML 1.2 the form
`0o10` is octal. The rule is off in the `default` and `relaxed` presets; turn it
on with `octal-values: enable`.

Only plain scalars are checked. A quoted scalar (`'010'`) is text, and a scalar
after a tag (`!!str 010`) has an explicit type. A number with a sign
(`-010`), with an underscore, or with the digit 8 or 9 (`089`) is not
reported, and neither is `0` alone.

**Reported as** `forbidden implicit octal value "010"` or `forbidden explicit
octal value "0o10"`, on the line where the number starts, at the column just
after its last character. Columns count characters (Unicode code points).

| Option | Default | Meaning |
| --- | --- | --- |
| `forbid-implicit-octal` | `true` | Reports numbers that start with `0`, such as `010`. |
| `forbid-explicit-octal` | `true` | Reports numbers that start with `0o`, such as `0o10`. |

**Valid values.** Both options are `true` or `false`, unquoted; a quoted word,
a number, or a list is an error (`option "forbid-implicit-octal" must be true
or false`). Option names are case-sensitive, and an unknown name is an error.
A configuration with a bad option is rejected with its position, and nothing
is linted.

**Fixable:** unsafe. `yamllint --fix` leaves it, because rewriting `010` as `8`
changes how the number is written and the value for a YAML 1.2 loader, which
reads `010` as 10; `--fix` never changes a value. Only
`yamllint --fix --unsafe-fixes` writes the value that the file has now under
YAML 1.1: `010` becomes the decimal number `8`, and `0o10`, which YAML 1.1
reads as text, becomes the quoted text `'0o10'`. A number in a document with
the directive `%YAML 1.2` is not fixed, because it has another value there;
write it by hand. Review the result. See [[fixing]].

A file with a syntax error is checked up to the error. The rule does not see
text that the YAML scanner could not read; fix the syntax problem first (see
[[syntax]]).

**Failing YAML** (from `bad`; the problems are at line 2, column 15 and at
line 3, column 11):

```yaml
---
city-code: 010
mode: 0o10
```

**Corrected YAML.** Quote a value that is text (from `good`):

```yaml
---
city-code: '010'
mode: '0o10'
```

**How to fix.** Run `yamllint --fix --unsafe-fixes` for what the Fixable line covers (review it). By hand:

1. If the value is a code that only looks like a number, quote it (`'010'`).
2. If it is a number, write it in decimal: `8` instead of `010`.
3. To allow one of the forms for the whole project, set the other option to
   `false` (the configuration of `config-implicit`). To skip the check for one
   line, put `# yamllint disable-line rule:octal-values` on the line above it,
   or at its end. To skip the rule everywhere use `octal-values: disable`.

See [[rules]], [[configuration]], and [[directives]].
