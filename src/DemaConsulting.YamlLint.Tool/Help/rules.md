---
title: Rules
summary: All 23 yamllint rules, which ones are checked now, and how to turn rules off.
aliases:
  - rule-list
  - checks
tags:
  - reference
order: 6
see-also:
  - configuration
  - directives
  - syntax
examples:
  - name: list
    kind: command
    language: shell
    description: List the cards of the rules that are checked. Each card has options and fixes.
    content: '{{tool}} help --tag rule'
    expect: 'yamllint help line-length'
  - name: long
    kind: source
    language: yaml
    save-as: long.yaml
    description: A line of 98 characters, which line-length reports with the default settings.
    content: |
      ---
      description: This sentence has many separate words, so this line is longer than eighty characters.
  - name: off
    kind: source
    language: yaml
    save-as: line-length-off.yaml
    description: A configuration that switches one rule off. Save it as .yamllint.yaml to use it.
    content: |
      extends: default
      rules:
        line-length: disable
  - name: check-on
    kind: command
    language: shell
    description: The rule reports the line. Exits 1.
    content: '{{tool}} long.yaml'
    exit: 1
    expect: '(line-length)'
  - name: check-off
    kind: command
    language: shell
    description: With the rule disabled the line passes. Exits 0.
    content: '{{tool}} -c line-length-off.yaml long.yaml'
---
YamlLint uses the rules of the Python tool `yamllint`. A rule is a check with
a name; the report names the rule of each problem in parentheses, and
`yamllint help <rule>` explains it. Each rule has a level, `error` or
`warning`, and some rules have options. The presets `default` and `relaxed`
set them; see [[configuration]].

**Checked now.** These fourteen rules report problems, and each has a card:

- `braces`, `brackets`, `colons`, `commas`, `comments`, `comments-indentation`,
  `hyphens`, `document-start`, `document-end`, `line-length`,
  `trailing-spaces`, `new-line-at-end-of-file`, `new-lines`, and
  `empty-lines`.
- `syntax` is not one of the 23 rules. It reports YAML that cannot be
  parsed, and it is always on; see [[syntax]].

**Accepted, not checked yet.** The other 9 rules are accepted in the
configuration, with their options, so a configuration written for the Python
yamllint loads. They report nothing until a later version checks them. More
rules are coming; run `yamllint help rules` after an update.

| Rule | Level in `default` | Checked now |
| --- | --- | --- |
| `anchors` | error | not yet |
| `braces` | error | yes: [[braces]] |
| `brackets` | error | yes: [[brackets]] |
| `colons` | error | yes: [[colons]] |
| `commas` | error | yes: [[commas]] |
| `comments` | warning | yes: [[comments]] |
| `comments-indentation` | warning | yes: [[comments-indentation]] |
| `document-end` | disabled | yes: [[document-end]] |
| `document-start` | warning | yes: [[document-start]] |
| `empty-lines` | error | yes: [[empty-lines]] |
| `empty-values` | disabled | not yet |
| `float-values` | disabled | not yet |
| `hyphens` | error | yes: [[hyphens]] |
| `indentation` | error | not yet |
| `key-duplicates` | error | not yet |
| `key-ordering` | disabled | not yet |
| `line-length` | error | yes: [[line-length]] |
| `new-line-at-end-of-file` | error | yes: [[new-line-at-end-of-file]] |
| `new-lines` | error | yes: [[new-lines]] |
| `octal-values` | disabled | not yet |
| `quoted-strings` | disabled | not yet |
| `trailing-spaces` | error | yes: [[trailing-spaces]] |
| `truthy` | warning | not yet |

**How to change a rule.**

1. Put a file `.yamllint.yaml` in the folder where you run the tool, or in a
   parent folder. For one run, use `-c <file>`, or `-d` with YAML text.
2. Turn a rule off with `rule-name: disable` under `rules:`. Turn it on with
   `enable`. Make it a warning, or set options, with a mapping:

```yaml
extends: default
rules:
  line-length:
    max: 120
    level: warning
  trailing-spaces: disable
```

3. To skip a rule for one line, a range, or one file, write a comment such as
   `# yamllint disable-line rule:line-length` in the file. See [[directives]].

Use [[#check-on]]
and [[#check-off]]
to see the effect of turning a rule off.
An unknown rule name in the configuration is an error with a suggestion.
Change one thing at a time: run the tool again after each change.
