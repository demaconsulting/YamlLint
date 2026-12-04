---
title: quoted-strings
summary: Rule quoted-strings. Requires, forbids, or limits quotes on string values.
aliases:
  - quotes
  - string-quotes
tags:
  - reference
  - rule
order: 27
see-also:
  - rules
  - configuration
  - directives
examples:
  - name: bad
    kind: source
    language: yaml
    save-as: plain-string.yaml
    description: A string value without quotes, and a number, which is not a string.
    content: |
      ---
      name: demo
      port: 8080
  - name: config-on
    kind: source
    language: yaml
    save-as: quoted.yaml
    description: A configuration that turns the rule on. Save it as .yamllint.yaml to use it.
    content: |
      ---
      extends: default
      rules:
        quoted-strings: enable
  - name: check-bad
    kind: command
    language: shell
    description: Lint the file with that configuration. The problem is at 2:7. Exits 1.
    content: '{{tool}} -c quoted.yaml plain-string.yaml'
    exit: 1
    expect: 'string value is not quoted with any quotes'
  - name: good
    kind: source
    language: yaml
    save-as: quoted-string.yaml
    description: The same text with the string quoted.
    content: |
      ---
      name: "demo"
      port: 8080
  - name: check-good
    kind: command
    language: shell
    description: Lint the corrected file with the same configuration. Exits 0 and prints nothing.
    content: '{{tool}} -c quoted.yaml quoted-string.yaml'
  - name: redundant
    kind: source
    language: yaml
    save-as: redundant.yaml
    description: A string that is quoted although it does not need quotes, and one that does.
    content: |
      ---
      name: "demo"
      port: "8080"
  - name: config-needed
    kind: source
    language: yaml
    save-as: only-when-needed.yaml
    description: A configuration that allows quotes only when they are needed, and then only single quotes.
    content: |
      ---
      extends: default
      rules:
        quoted-strings:
          required: only-when-needed
          quote-type: single
  - name: check-needed
    kind: command
    language: shell
    description: The quotes of name are reported at 2:7; those of port are needed, as 8080 is a number. Exits 1.
    content: '{{tool}} -c only-when-needed.yaml redundant.yaml'
    exit: 1
    expect: 'string value is redundantly quoted with single quotes'
  - name: check-default
    kind: command
    language: shell
    description: The rule is off in the default preset, so the first file passes. Exits 0.
    content: '{{tool}} plain-string.yaml'
---
Rule `quoted-strings` controls whether string values are written with quotes
and which quotes. A number, a boolean, `null`, or a date is not a string and
is never required to be quoted. Keys are checked only with `check-keys`. The
rule is off in the `default` and `relaxed` presets: turn it on with
`quoted-strings: enable`.

## Reported as

`string value is not quoted with any quotes` (the kind of quotes is the value
of `quote-type`), `string value is not quoted` (for `extra-required`), and
`string value is redundantly quoted with any quotes`, with `key` instead of
`value` for a key, at the first character of the scalar. Columns count
characters (Unicode code points). With the rule on, this file has a problem
at line 2, column 7 (full file: [[#bad]]):

```yaml
---
name: demo
port: 8080
```

## How to fix

Fixable: partial. `yamllint --fix` adds the allowed quotes to a string
(single quotes when any kind is allowed), changes quotes of the wrong kind, or
removes quotes that the string does not need, and keeps the value, so the
loaded data does not change. A string that the allowed quotes cannot hold (a
value with a line break in single quotes), and a string that loaders read
differently when it is plain in a flow collection (one with a `?`, or a `:` at
its start or end, or in a key), are not fixed. Such a quoted string in a flow
collection is not reported as redundantly quoted either, unlike in yamllint,
because its quotes cannot be removed without changing the data (more in
[[fixing]]).

By hand:

1. Put the allowed quotes around the string, or around its text if you
   changed the options:

   ```yaml
   ---
   name: "demo"
   port: 8080
   ```

2. If you want quotes only where they are needed, use the configuration that
   sets `required: only-when-needed` (full file: [[#config-needed]]); it
   reports `name` of `redundant.yaml` and leaves `port`, because `8080`
   without quotes would be a number.
3. To skip one finding, write `# yamllint disable-line rule:quoted-strings`
   above the line that is reported.

## Options

- quote-type: `single`, `double`, `consistent` (the quotes of the first
  quoted string), or `any`. Default `any`.
- required: `true`; `false` (quotes are optional); or `only-when-needed`
  (quotes only if needed). Default `true`.
- extra-required: patterns of plain strings that must be quoted. Not with
  `required: true`. Default `[]`.
- extra-allowed: patterns of quoted strings that are never redundant. Only
  with `only-when-needed`. Default `[]`.
- allow-quoted-quotes: accept other quotes for a string that holds the
  allowed kind of quote. Default `false`.
- check-keys: apply the rule to keys too. A key that has a tag is checked as
  a value. Default `false`.

`quote-type` is one of the four words. `required` is `true` or `false`
(unquoted) or the word `only-when-needed`. `extra-required` and
`extra-allowed` are lists of text values, each a regular expression (`.NET`
syntax, which is like the syntax of Python for common patterns). The other
options are `true` or `false`, unquoted. Any other value, a pattern that is
not a valid regular expression, and a combination that is not allowed (see
the list above) are errors that name the option. Option names are
case-sensitive, and an unknown name is an error. A configuration with a bad
option is rejected with its position, and nothing is linted.

## Details

The rule looks at the plain, single-quoted, and double-quoted scalars that
follow a hyphen, a colon, a comma, or an opening bracket, or a tag. Scalars
that follow an anchor, a scalar that stands alone in a document, and block
scalars (`|` and `>`) are not checked.

A string needs quotes when the text would load as another type without them
(`"true"`, `"8080"`, `"null"`, `"2001-01-01"`, `""`), or would not read back
as the same plain text (a leading or trailing space, a tab, a leading `-`,
`?`, `:`, `#`, `&`, `*`, `!`, `|`, `>`, `%`, `@`, or a quote, a `: ` or ` #`
inside, and in a flow collection also a comma or a bracket).
`required: only-when-needed` uses this decision.

A file with a syntax error is checked up to the error. The rule does not see
text that the YAML scanner could not read, so fix the syntax problem first
(more in [[syntax]]).
