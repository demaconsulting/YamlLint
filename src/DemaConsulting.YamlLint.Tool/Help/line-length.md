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
  - name: literal
    kind: source
    language: yaml
    save-as: script.yaml
    description: A script in a literal block, with a line of 86 characters.
    content: |
      ---
      run: |
        curl --fail --silent --location --output tool.tar.gz https://example.com/tool.tar.gz
  - name: fix-literal
    kind: command
    language: shell
    description: The fix leaves the script line and says why. Exits 1.
    content: '{{tool}} --fix script.yaml'
    exit: 1
    expect: 'not fixed (line-length): cannot shorten without changing how the value is written'
---
Rule `line-length` reports a line with more characters than `max`. It counts
characters (Unicode code points), not bytes, and a line of exactly `max`
characters passes. It is an error in the `default` preset and a warning in
the `relaxed` preset.

## Reported as

`line too long (98 > 80 characters)` at the line and at column `max` + 1,
which is the first character over the limit. This file has one line of 98
characters (full file: [[#bad]]):

```yaml
---
description: This sentence has many separate words, so this line is longer than eighty characters.
```

## How to fix

Fixable: partial. `yamllint --fix` shortens a line only where every value
keeps how it is written: a comment on its own line is re-wrapped, plain and
quoted text breaks at single spaces, the paragraph of a folded scalar (`>`)
is re-flowed, and a flow collection breaks after commas. It never rewrites a
literal block (`|`), a key, or a long word, and never moves a comment that
stands behind a value. Such a line stays, and the fix prints a `not fixed`
note that says why (full file: [[#literal]]). With --unsafe-fixes, a quoted
value with line breaks can become a folded block (more in
[[fixing/long-lines]]).

By hand:

1. To break the line by hand, prefer breaking the value: use `>-` for text,
   or a block list for long lists. `>-` joins the lines with spaces and keeps
   no final line break (full file: [[#good]]). Do not break a double-quoted
   string unless you know YAML folding.

   ```yaml
   ---
   description: >-
     This sentence has many separate words, so this line is no longer
     than eighty characters.
   ```

2. If the line is one long word, such as a list item or comment that holds a
   URL, leave it; the default already allows it (full file: [[#url]]). A
   `key: value` line is only allowed with
   `allow-non-breakable-inline-mappings: true`.
3. If the whole project needs longer lines, raise `max` in `.yamllint.yaml`
   (full file: [[#config-max]]):

   ```yaml
   rules:
     line-length:
       max: 120
   ```

4. To skip one line, put `# yamllint disable-line rule:line-length` on the
   line above it, or at its end. To skip the rule everywhere, use
   `line-length: disable`.

## Options

- max: longest allowed line, a whole number from 0 to 2147483647. Default
  `80`.
- allow-non-breakable-words: allow a long line whose text is one word.
  Default `true`.
- allow-non-breakable-inline-mappings: also allow `key: value` with one word
  as value. Default `false`.

`max` is an unquoted whole number from 0 to 2147483647; a negative number, a
fraction, a quoted number, or text is an error
(`option "max" must be a whole number at least 0`). The two `allow-...`
options are `true` or `false` (unquoted). Option names are case-sensitive,
and an unknown name is an error. A configuration with a bad option is
rejected with its position, and nothing is linted.

## Details

A line is one word when it has no space after any leading spaces, one leading
`#` or `-`, and the spaces that follow it. That lets a URL or a long path in
a list item or comment pass without a directive. The `relaxed` preset sets
`allow-non-breakable-inline-mappings: true` and uses the level `warning`.
