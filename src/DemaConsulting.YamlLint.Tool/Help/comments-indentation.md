---
title: comments-indentation
summary: Rule comments-indentation. A comment must be indented like the content.
aliases:
  - comment-indent
tags:
  - reference
  - rule
order: 23
see-also:
  - rules
  - configuration
  - directives
  - comments
examples:
  - name: bad
    kind: source
    language: yaml
    save-as: misplaced-comment.yaml
    description: A comment between two list entries that is indented more than both.
    content: |
      ---
      items:
        - one
          # misplaced
        - two
  - name: check-bad
    kind: command
    language: shell
    description: Lint it with --strict, as the rule is a warning. The problem is at 4:5. Exits 2.
    content: '{{tool}} --strict misplaced-comment.yaml'
    exit: 2
    expect: 'comment not indented like content'
  - name: good
    kind: source
    language: yaml
    save-as: aligned-comment.yaml
    description: The same text with the comment indented like the entries.
    content: |
      ---
      items:
        - one
        # aligned
        - two
  - name: check-good
    kind: command
    language: shell
    description: Lint the corrected file. Exits 0 and prints nothing.
    content: '{{tool}} --strict aligned-comment.yaml'
  - name: config-off
    kind: source
    language: yaml
    save-as: any-indent.yaml
    description: A configuration that turns the rule off. Save it as .yamllint.yaml to use it.
    content: |
      ---
      extends: default
      rules:
        comments-indentation: disable
  - name: check-off
    kind: command
    language: shell
    description: With the rule disabled the first file passes. Exits 0.
    content: '{{tool}} --strict -c any-indent.yaml misplaced-comment.yaml'
---
Rule `comments-indentation` checks the indentation of each comment that is on
a line of its own. The comment must be indented like the content before it or
like the content after it. It is a warning in the `default` preset and the
rule is off in the `relaxed` preset.

## Reported as

`comment not indented like content` at the number sign of the comment.
Columns count characters (Unicode code points). This file has a problem at
line 4, column 5 (full file: [[#bad]]):

```yaml
---
items:
  - one
    # misplaced
  - two
```

## How to fix

Fixable: yes. `yamllint --fix` indents the comment like the nearer of the
lines around it (more in [[fixing]]).

By hand:

1. Change the indentation of the comment to that of the line before it or of
   the line after it. A comment about the next entry is usually indented like
   that entry. Here the comment is indented like the entries around it (full
   file: [[#good]]):

   ```yaml
   ---
   items:
     - one
     # aligned
     - two
   ```

2. If you indent comments in your own way, switch the rule off for the whole
   project (full file: [[#config-off]]):

   ```yaml
   rules:
     comments-indentation: disable
   ```

3. To skip the check for one comment, put
   `# yamllint disable-line rule:comments-indentation` on the line above it.
   To skip the rule everywhere, use `comments-indentation: disable`.

## Options

None. A configuration that gives this rule an option is an error, and nothing
is linted.

## Details

The content before is the line where the previous token of the YAML text
starts, and the content after is the next token. A comment that follows other
comments must be indented like the first of them. A comment that follows
content on its line (`key: value # c`) is not checked, and neither is the
first comment after a block scalar, whose lines can be indented as you like.

A file with a syntax error is checked up to the error. The rule does not see
text that the YAML scanner could not read, so fix the syntax problem first
(more in [[syntax]]).
