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
Rule `comments-indentation` checks the indentation of each comment that is on a
line of its own. The comment must be indented like the content before it or
like the content after it. The content before is the line where the previous
token of the YAML text starts, and the content after is the next token. A
comment that follows other comments must be indented like the first of them. A
comment that follows content on its line (`key: value # c`) is not checked,
and neither is the first comment after a block scalar, whose lines can be
indented as you like. It is a warning in the `default` preset and the rule is
off in the `relaxed` preset.

**Reported as** `comment not indented like content` at the number sign of the
comment. Columns count characters (Unicode code points).

**Fixable:** yes. `yamllint --fix` indents the comment like the nearer of the
lines around it. See [[fixing]].

**Options.** None. A configuration that gives this rule an option is an error,
and nothing is linted.

A file with a syntax error is checked up to the error. The rule does not see
text that the YAML scanner could not read; fix the syntax problem first (see
[[syntax]]).

**Failing YAML** (from `bad`; the problem is at line 4, column 5):

```yaml
---
items:
  - one
    # misplaced
  - two
```

**Corrected YAML.** Indent the comment like the entries around it (from
`good`):

```yaml
---
items:
  - one
  # aligned
  - two
```

**How to fix.**

1. Run `yamllint --fix`, or change the indentation of the comment to that of
   the line before it or of
   the line after it. A comment about the next entry is usually indented like
   that entry.
2. If you indent comments in your own way, switch the rule off for the whole
   project (the configuration of `config-off`):

```yaml
rules:
  comments-indentation: disable
```

3. To skip the check for one comment, put `# yamllint disable-line
   rule:comments-indentation` on the line above it. To skip the rule
   everywhere use `comments-indentation: disable`.

See [[rules]], [[configuration]], [[directives]], and [[comments]].
