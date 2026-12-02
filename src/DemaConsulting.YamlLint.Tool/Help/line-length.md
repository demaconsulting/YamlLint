---
title: line-length
summary: Rule line-length. Reports lines longer than a maximum.
aliases:
  - long-lines
tags:
  - reference
  - rule
order: 10
see-also:
  - rules
  - configuration
  - directives
examples:
  - name: bad
    kind: source
    language: yaml
    save-as: long.yaml
    description: A line of 98 characters, which is over the default maximum of 80.
    content: |
      ---
      description: This sentence has many separate words, so this line is longer than eighty characters.
  - name: check-bad
    kind: command
    language: shell
    description: Lint the long line. Exits 1.
    content: '{{tool}} long.yaml'
    exit: 1
    expect: 'line too long (98 > 80 characters)'
  - name: good
    kind: source
    language: yaml
    save-as: wrapped.yaml
    description: The same text as a folded scalar, with every line under the maximum.
    content: |
      ---
      description: >-
        This sentence has many separate words, so this line is no longer
        than eighty characters.
  - name: check-good
    kind: command
    language: shell
    description: Lint the wrapped text. Exits 0 and prints nothing.
    content: '{{tool}} wrapped.yaml'
  - name: url
    kind: source
    language: yaml
    save-as: url.yaml
    description: A list item that is one long word; it passes with the default options.
    content: |
      ---
      links:
        - https://example.com/a/very/long/address/that/has/no/spaces/in/it/and/keeps/going/on/and/on/and/on
  - name: check-url
    kind: command
    language: shell
    description: A line that cannot be broken is allowed. Exits 0.
    content: '{{tool}} url.yaml'
  - name: config-max
    kind: source
    language: yaml
    save-as: max-120.yaml
    description: A configuration that raises the maximum. Save it as .yamllint.yaml to use it.
    content: |
      ---
      extends: default
      rules:
        line-length:
          max: 120
  - name: check-max
    kind: command
    language: shell
    description: The 98-character line is fine with a maximum of 120. Exits 0.
    content: '{{tool}} -c max-120.yaml long.yaml'
  - name: config-strict
    kind: source
    language: yaml
    save-as: strict.yaml
    description: A configuration that turns off the exception for lines without spaces.
    content: |
      ---
      extends: default
      rules:
        line-length:
          allow-non-breakable-words: false
  - name: check-strict
    kind: command
    language: shell
    description: The address line is now too long. Exits 1.
    content: '{{tool}} -c strict.yaml url.yaml'
    exit: 1
    expect: 'line too long (101 > 80 characters)'
---
Rule `line-length` reports a line with more characters than `max`. It counts
characters (Unicode code points), not bytes, and a line of exactly `max`
characters passes. It is an error in the `default` preset and a warning in the
`relaxed` preset.

**Reported as** `line too long (98 > 80 characters)` at the line and at column
`max` + 1, which is the first character over the limit.

**Fixable:** partial. `yamllint --fix` wraps the line without changing the
value: comments are re-wrapped, plain, quoted, and folded text breaks at single
spaces, flow collections break after commas, and as a last resort a value
becomes a double-quoted scalar. A URL in a comment is a word that stays whole,
list items and commented-out YAML are wrapped with a hanging indent, and a
comment behind a value moves above it. A long key becomes an explicit key with a
double-quoted scalar, and a list item in a comment that is one long URL puts the
URL on a line of its own. Aliases, anchors, tags, and directives are left. See
[[fixing]].

| Option | Default | Meaning |
| --- | --- | --- |
| `max` | `80` | Longest allowed line, a whole number from 0 to 2147483647. |
| `allow-non-breakable-words` | `true` | Allow a long line whose text is one word. |
| `allow-non-breakable-inline-mappings` | `false` | Also allow `key: value` with one word as value. |

**Valid values.** `max` is an unquoted whole number from 0 to 2147483647; a
negative number, a fraction, a quoted number, or text is an error (`option
"max" must be a whole number at least 0`). The two `allow-...` options are
`true` or `false` (unquoted). Option names are case-sensitive, and an unknown
name is an error. A configuration with a bad option is rejected with its
position, and nothing is linted.

A line is one word when it has no space after any leading spaces, one leading
`#` or `-`, and the spaces that follow it. That lets a URL or a long path in a
list item or comment pass without a directive. The `relaxed` preset sets
`allow-non-breakable-inline-mappings: true` and uses the level `warning`.

**Failing YAML** (one line of 98 characters, from `bad`):

```yaml
---
description: This sentence has many separate words, so this line is longer than eighty characters.
```

**Corrected YAML.** Break the text into a folded scalar (`>-` joins the lines
with spaces and keeps no final line break), from `good`:

```yaml
---
description: >-
  This sentence has many separate words, so this line is no longer
  than eighty characters.
```

**How to fix.**

1. Run `yamllint --fix` to wrap the line. To break it by hand, prefer breaking
   the value: use `>-` for text, or a block list for long
   lists. Do not break a double-quoted string unless you know YAML folding.
2. If the line is one long word, such as a list item or comment that holds a
   URL, leave it; the default already allows it. A `key: value` line is only
   allowed with `allow-non-breakable-inline-mappings: true`.
3. If the whole project needs longer lines, raise `max` in `.yamllint.yaml`:

```yaml
rules:
  line-length:
    max: 120
```

4. To skip one line, put `# yamllint disable-line rule:line-length` on the
   line above it, or at its end. To skip the rule everywhere use
   `line-length: disable`.

See [[rules]], [[configuration]], and [[directives]].
