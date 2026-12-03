---
title: float-values
summary: Rule float-values. Limits float forms such as .5, 10e-6, .nan, and .inf.
aliases:
  - floats
tags:
  - reference
  - rule
order: 26
see-also:
  - rules
  - configuration
  - directives
  - octal-values
examples:
  - name: config-on
    kind: source
    language: yaml
    save-as: float-on.yaml
    description: A configuration that forbids the short and scientific forms. Save it as .yamllint.yaml to use it.
    content: |
      ---
      extends: default
      rules:
        float-values:
          require-numeral-before-decimal: true
          forbid-scientific-notation: true
  - name: bad
    kind: source
    language: yaml
    save-as: float-bad.yaml
    description: A file with a decimal that starts with the point and a number with an exponent.
    content: |
      ---
      angle: .5
      step: 10e-6
  - name: check-bad
    kind: command
    language: shell
    description: Lint it with that configuration. The problems are at 2:8 and at 3:7. Exits 1.
    content: '{{tool}} -c float-on.yaml float-bad.yaml'
    exit: 1
    expect: 'forbidden decimal missing 0 prefix ".5"'
  - name: good
    kind: source
    language: yaml
    save-as: float-good.yaml
    description: The same numbers in the allowed forms.
    content: |
      ---
      angle: 0.5
      step: 0.00001
  - name: check-good
    kind: command
    language: shell
    description: Lint the corrected file. Exits 0 and prints nothing.
    content: '{{tool}} -c float-on.yaml float-good.yaml'
  - name: nan
    kind: source
    language: yaml
    save-as: float-nan.yaml
    description: A file with a value that is not a number, and an infinite value.
    content: |
      ---
      reading: .NaN
      limit: -.inf
  - name: config-special
    kind: source
    language: yaml
    save-as: float-special.yaml
    description: A configuration that forbids the values that are not numbers and the infinite values.
    content: |
      ---
      extends: default
      rules:
        float-values:
          forbid-nan: true
          forbid-inf: true
  - name: check-special
    kind: command
    language: shell
    description: Both values are reported, at 2:10 and at 3:8. Exits 1.
    content: '{{tool}} -c float-special.yaml float-nan.yaml'
    exit: 1
    expect: 'forbidden infinite value "-.inf"'
---
Rule `float-values` limits the forms of floating-point numbers. YAML allows a
decimal that starts with the point (`.5`), a number with an exponent (`10e-6`),
a value that is not a number (`.nan`), and the infinite values (`.inf`,
`-.inf`). All four options are `false` by default, so the rule reports nothing
until you switch a check on. The rule is off in the `default` and `relaxed`
presets; turn it on with `float-values: enable` or with its options.

Only plain scalars are checked. A quoted scalar (`'.5'`) is text, and a scalar
after a tag (`!!str .5`) has an explicit type.

**Reported as** one of the messages below, at the first character of the
number. For one number the messages come in this order. Columns count
characters (Unicode code points).

| Option | Default | Meaning |
| --- | --- | --- |
| `require-numeral-before-decimal` | `false` | Requires a digit before the point (`0.5`, not `.5`). |
| `forbid-scientific-notation` | `false` | Forbids an exponent (`10e-6`). |
| `forbid-nan` | `false` | Forbids `.nan`, `.NaN`, and `.NAN`. |
| `forbid-inf` | `false` | Forbids `.inf`, `.Inf`, and `.INF`, with an optional sign. |

The messages are `forbidden decimal missing 0 prefix ".5"`, `forbidden
scientific notation "10e-6"`, `forbidden not a number value ".NaN"`, and
`forbidden infinite value ".inf"`, each with the number as written.

**Valid values.** All options are `true` or `false`, unquoted; a quoted word,
a number, or a list is an error (`option "forbid-nan" must be true or false`).
Option names are case-sensitive, and an unknown name is an error. A
configuration with a bad option is rejected with its position, and nothing is
linted.

**Fixable:** unsafe. `yamllint --fix` leaves it, because the rewrite changes how
the number is written, and `--fix` never changes a value. Only
`yamllint --fix --unsafe-fixes` writes a decimal that starts with the point
with a zero (`.5` becomes `0.5`), and a number with an exponent as a decimal
with the same value (`1.0e-3` becomes `0.001`). A forbidden `.nan` or `.inf`
has no other spelling, so it is not fixed. A YAML 1.1 loader reads a number
such as `1e3` or `-.5` as text, and writing it out would turn it into a
number, so it is not fixed either; quote it or write it by hand. Review the
result. See [[fixing]].

A file with a syntax error is checked up to the error. The rule does not see
text that the YAML scanner could not read; fix the syntax problem first (see
[[syntax]]).

**Failing YAML** (from `bad`; the problems are at line 2, column 8 and at
line 3, column 7):

```yaml
---
angle: .5
step: 10e-6
```

**Corrected YAML.** Write the numbers in the allowed forms (from `good`):

```yaml
---
angle: 0.5
step: 0.00001
```

**How to fix.** Run `yamllint --fix --unsafe-fixes` for what the Fixable line covers (review it). By hand:

1. Put a `0` before the point, and write numbers with an exponent as plain
   decimals.
2. A value that is not a number or is infinite must be replaced by your own
   convention, such as a missing key or a large number.
3. To skip the check for one line, put `# yamllint disable-line
   rule:float-values` on the line above it, or at its end. To skip the rule
   everywhere use `float-values: disable`.

See [[rules]], [[configuration]], and [[directives]].
