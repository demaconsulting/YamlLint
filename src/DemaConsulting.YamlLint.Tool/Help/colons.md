---
title: colons
summary: Rule colons. Limits the spaces before and after a colon in a mapping.
aliases:
  - colon-spacing
tags:
  - reference
  - rule
order: 17
see-also:
  - rules
  - configuration
  - directives
examples:
  - name: bad
    kind: source
    language: yaml
    save-as: spaced-colons.yaml
    description: A key with a space before its colon, and a value that is far from its colon.
    content: |
      ---
      name : demo
      items:
        key:    value
  - name: check-bad
    kind: command
    language: shell
    description: Lint the file. The problems are at 2:5 and at 4:10. Exits 1.
    content: '{{tool}} spaced-colons.yaml'
    exit: 1
    expect: 'too many spaces before colon'
  - name: good
    kind: source
    language: yaml
    save-as: tight-colons.yaml
    description: The same text with no space before a colon and one space after it.
    content: |
      ---
      name: demo
      items:
        key: value
  - name: check-good
    kind: command
    language: shell
    description: Lint the corrected file. Exits 0 and prints nothing.
    content: '{{tool}} tight-colons.yaml'
  - name: aligned
    kind: source
    language: yaml
    save-as: aligned.yaml
    description: A mapping whose values are aligned in a column.
    content: |
      ---
      name:    demo
      version: 1
  - name: check-aligned
    kind: command
    language: shell
    description: The aligned values are reported with the default options. Exits 1.
    content: '{{tool}} aligned.yaml'
    exit: 1
    expect: 'too many spaces after colon'
  - name: config-aligned
    kind: source
    language: yaml
    save-as: allow-aligned.yaml
    description: A configuration that accepts any number of spaces after a colon. Save it as .yamllint.yaml to use it.
    content: |
      ---
      extends: default
      rules:
        colons:
          max-spaces-after: -1
  - name: check-config-aligned
    kind: command
    language: shell
    description: With the check after the colon switched off, the aligned values pass. Exits 0.
    content: '{{tool}} -c allow-aligned.yaml aligned.yaml'
---
Rule `colons` counts the characters between a key and the colon that follows
it, and between that colon and the value. It also checks the space after the
question mark of an explicit key (`? key`). The colons of flow mappings
(`{a: 1}`) are checked in the same way as those of block mappings. It is an
error in the `default` preset and a warning in the `relaxed` preset, with the
default options.

**Reported as** `too many spaces before colon` or `too many spaces after
colon` at the last space that is over the limit, which is the character just
before the colon or the value, and `too many spaces after question mark` for an
explicit key. Nothing is reported when the value is on the next line, when
only a comment follows the colon, or when the colon ends the line. As in
yamllint, an alias key (`*a : value`) that has exactly one space before its
colon is not checked on either side, because an alias name may contain a colon
and the space is the only way to end it. Columns
count characters (Unicode code points).

**Fixable:** yes. `yamllint --fix` sets the spaces before and after the colon,
and after the question mark of an explicit key. See [[fixing]].

| Option | Default | Meaning |
| --- | --- | --- |
| `max-spaces-before` | `0` | Most spaces between a key and its colon. `-1` switches the check off. |
| `max-spaces-after` | `1` | Most spaces after the colon, or after the question mark of an explicit key. `-1` is off. |

**Valid values.** Both options are unquoted whole numbers from -1 to
2147483647. A number below -1, a fraction, a quoted number, or text is an error
(`option "max-spaces-before" must be a whole number at least -1`). Option
names are case-sensitive, and an unknown name is an error. A configuration
with a bad option is rejected with its position, and nothing is linted.

A file with a syntax error is checked up to the error. The rule does not see
text that the YAML scanner could not read; fix the syntax problem first (see
[[syntax]]).

**Failing YAML** (from `bad`; the problems are at line 2, column 5 and at line
4, column 10):

```yaml
---
name : demo
items:
  key:    value
```

**Corrected YAML.** Put the colon right after the key and one space after the
colon (from `good`):

```yaml
---
name: demo
items:
  key: value
```

**How to fix.**

1. Run `yamllint --fix`, or remove the spaces before the colon and reduce the
   spaces after it to one by hand.
2. If your files align values in a column, allow it for the whole project
   (the configuration of `config-aligned`), or allow a larger number:

```yaml
rules:
  colons:
    max-spaces-after: 3
```

3. To skip the check for one line, put `# yamllint disable-line
   rule:colons` on the line above it, or at its end. To skip the rule
   everywhere use `colons: disable`.

See [[rules]], [[configuration]], and [[directives]].
