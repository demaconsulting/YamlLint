---
title: hyphens
summary: Rule hyphens. Limits the spaces after the hyphen of a list entry.
aliases:
  - hyphen-spacing
tags:
  - reference
  - rule
order: 19
see-also:
  - rules
  - configuration
  - directives
examples:
  - name: bad
    kind: source
    language: yaml
    save-as: spaced-hyphens.yaml
    description: A list whose entries are far from their hyphens.
    content: |
      ---
      items:
        -   one
        -   two
  - name: check-bad
    kind: command
    language: shell
    description: Lint the file. The problems are at 3:6 and at 4:6. Exits 1.
    content: '{{tool}} spaced-hyphens.yaml'
    exit: 1
    expect: 'too many spaces after hyphen'
  - name: good
    kind: source
    language: yaml
    save-as: tight-hyphens.yaml
    description: The same list with one space after each hyphen.
    content: |
      ---
      items:
        - one
        - two
  - name: check-good
    kind: command
    language: shell
    description: Lint the corrected file. Exits 0 and prints nothing.
    content: '{{tool}} tight-hyphens.yaml'
  - name: config-wide
    kind: source
    language: yaml
    save-as: wide-hyphens.yaml
    description: A configuration that accepts up to three spaces after a hyphen. Save it as .yamllint.yaml to use it.
    content: |
      ---
      extends: default
      rules:
        hyphens:
          max-spaces-after: 3
  - name: check-wide
    kind: command
    language: shell
    description: With up to three spaces allowed, the first file passes. Exits 0.
    content: '{{tool}} -c wide-hyphens.yaml spaced-hyphens.yaml'
---
Rule `hyphens` counts the characters between the hyphen of an entry of a block
list and the content of the entry. The content may be a scalar, a key
(`-   name: value`), or another hyphen (`-   - a`), and the spaces are counted
up to it. A hyphen that ends its line has no content on that line and is not
reported. A hyphen inside a flow collection or a scalar is not a list entry and
is not checked. It is an error in the `default` preset and a warning in the
`relaxed` preset, with the default option.

**Reported as** `too many spaces after hyphen` at the last space, which is the
character just before the content. Columns count characters (Unicode code
points).

**Fixable:** yes. `yamllint --fix` reduces the spaces after each hyphen to the
allowed number. See [[fixing]].

| Option | Default | Meaning |
| --- | --- | --- |
| `max-spaces-after` | `1` | Most spaces allowed after the hyphen. `-1` switches the check off. |

**Valid values.** `max-spaces-after` is an unquoted whole number from -1 to
2147483647. A number below -1, a fraction, a quoted number, or text is an error
(`option "max-spaces-after" must be a whole number at least -1`). Option
names are case-sensitive, and an unknown name is an error. A configuration
with a bad option is rejected with its position, and nothing is linted.

A file with a syntax error is checked up to the error. The rule does not see
text that the YAML scanner could not read; fix the syntax problem first (see
[[syntax]]).

**Failing YAML** (from `bad`; the problems are at line 3, column 6 and at line
4, column 6):

```yaml
---
items:
  -   one
  -   two
```

**Corrected YAML.** Put one space between the hyphen and the entry (from
`good`):

```yaml
---
items:
  - one
  - two
```

**How to fix.**

1. Run `yamllint --fix`, or reduce the spaces after each hyphen to one.
2. If your files indent list content on purpose, allow a larger number for the
   whole project (the configuration of `config-wide`), or switch the check
   off:

```yaml
rules:
  hyphens:
    max-spaces-after: -1
```

3. To skip the check for one line, put `# yamllint disable-line
   rule:hyphens` on the line above it, or at its end. To skip the rule
   everywhere use `hyphens: disable`.

See [[rules]], [[configuration]], and [[directives]].
