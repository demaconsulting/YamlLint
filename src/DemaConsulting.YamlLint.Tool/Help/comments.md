---
title: comments
summary: Rule comments. Checks the spaces around the number sign of a comment.
aliases:
  - comment-style
tags:
  - reference
  - rule
order: 22
see-also:
  - rules
  - configuration
  - directives
  - comments-indentation
examples:
  - name: bad
    kind: source
    language: yaml
    save-as: close-comment.yaml
    description: A comment that has no space after its number sign and follows its content by one space.
    content: |
      ---
      name: demo #note
      items:
        - one
  - name: check-bad
    kind: command
    language: shell
    description: Lint it with --strict, as the rule is a warning. The problems are at 2:12 and 2:13. Exits 2.
    content: '{{tool}} --strict close-comment.yaml'
    exit: 2
    expect: 'too few spaces before comment: expected 2'
  - name: good
    kind: source
    language: yaml
    save-as: tidy-comment.yaml
    description: The same text with two spaces before the comment and a space after the number sign.
    content: |
      ---
      name: demo  # note
      items:
        - one
  - name: check-good
    kind: command
    language: shell
    description: Lint the corrected file. Exits 0 and prints nothing.
    content: '{{tool}} --strict tidy-comment.yaml'
  - name: commented-out
    kind: source
    language: yaml
    save-as: commented-out.yaml
    description: A setting that was commented out by putting the number sign right before it.
    content: |
      ---
      name: demo
      #debug: true
  - name: check-commented-out
    kind: command
    language: shell
    description: The default options report the comment at 3:2. Exits 2.
    content: '{{tool}} --strict commented-out.yaml'
    exit: 2
    expect: 'missing starting space in comment'
  - name: config-commented-out
    kind: source
    language: yaml
    save-as: allow-commented-out.yaml
    description: A configuration that does not require the space. Save it as .yamllint.yaml to use it.
    content: |
      ---
      extends: default
      rules:
        comments:
          require-starting-space: false
  - name: check-config-commented-out
    kind: command
    language: shell
    description: With the space not required, the file passes. Exits 0.
    content: '{{tool}} --strict -c allow-commented-out.yaml commented-out.yaml'
---
Rule `comments` checks the style of the comments of a YAML file in two ways.
A comment must have a space after its number signs (`# text`, `## text`, or
just `#`), and a comment that follows content on the same line must be
separated from it by enough spaces. A number sign inside a scalar, such as a
quoted string, a plain scalar like `a#b`, or the text of a block scalar, is
not a comment. A comment on the header line of a block scalar (`key: |  # note`)
is not checked either. It is a warning in the `default` preset and the rule is
off in the `relaxed` preset.

**Reported as** one of two messages:

- `missing starting space in comment` at the first character after the number
  signs of the comment. The shebang `#!` at the first column of the first line
  of the file is accepted unless you switch that off.
- `too few spaces before comment: expected N` at the number sign, where `N` is
  the option `min-spaces-from-content`. Only a comment that follows content on
  its line is checked, such as `key: value # c`, `--- # c`, `- # c`, and
  `[a, # c`. A comment on a line of its own has no content before it.

Both can be reported for one comment. Columns count characters (Unicode code
points).

**Fixable:** yes. `yamllint --fix` adds the missing space after the number
signs and the missing spaces before a comment that follows content. See
[[fixing]].

| Option | Default | Meaning |
| --- | --- | --- |
| `require-starting-space` | `true` | `true` requires a space, or the end of the line, after the number signs. |
| `ignore-shebangs` | `true` | `true` accepts `#!` at the first column of the first line without a space. |
| `min-spaces-from-content` | `2` | Fewest spaces between content and a comment. `-1` switches the check off. |

**Valid values.** `require-starting-space` and `ignore-shebangs` are `true` or
`false`, unquoted. `min-spaces-from-content` is an unquoted whole number from
-1 to 2147483647; a number below -1, a fraction, a quoted number, or text is an
error (`option "min-spaces-from-content" must be a whole number at least -1`).
Option names are case-sensitive, and an unknown name is an error. A
configuration with a bad option is rejected with its position, and nothing is
linted.

A file with a syntax error is checked up to the error. The rule does not see
text that the YAML scanner could not read; fix the syntax problem first (see
[[syntax]]).

**Failing YAML** (from `bad`; the problems are at line 2, columns 12 and 13):

```yaml
---
name: demo #note
items:
  - one
```

**Corrected YAML.** Put two spaces before the comment and a space after the
number sign (from `good`):

```yaml
---
name: demo  # note
items:
  - one
```

**How to fix.**

1. Run `yamllint --fix`, or add a space after the number sign of the comment
   by hand, and move a comment that
   follows content to at least two spaces from it.
2. If your files comment out settings with a number sign right before them, or
   use one space before comments, change the options for the whole project
   (the configuration of `config-commented-out`):

```yaml
rules:
  comments:
    require-starting-space: false
    min-spaces-from-content: 1
```

3. To skip the check for one line, put `# yamllint disable-line
   rule:comments` on the line above it, or at its end. To skip the rule
   everywhere use `comments: disable`.

See [[rules]], [[configuration]], [[directives]], and
[[comments-indentation]].
