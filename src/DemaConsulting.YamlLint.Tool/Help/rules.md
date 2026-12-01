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
  - fixing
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

**Checked now.** These eighteen rules report problems, and each has a card:

- `braces`, `brackets`, `colons`, `commas`, `comments`, `comments-indentation`,
  `hyphens`, `document-start`, `document-end`, `line-length`,
  `trailing-spaces`, `new-line-at-end-of-file`, `new-lines`, `empty-lines`,
  `truthy`, `octal-values`, `float-values`, and `empty-values`.
- `syntax` is not one of the 23 rules. It reports YAML that cannot be
  parsed, and it is always on; see [[syntax]].

**Levels in the presets.** `extends: default` enables the rules of the table
at the level in the column `default`, and `extends: relaxed` at the level in
the column `relaxed`; `disabled` means that the preset leaves the rule off. A
rule that is not checked yet is listed too, because a configuration may name it.

**Accepted, not checked yet.** The other 5 rules are accepted in the
configuration, with their options, so a configuration written for the Python
yamllint loads. They report nothing until a later version checks them. More
rules are coming; run `yamllint help rules` after an update.

| Rule | Level in `default` | Level in `relaxed` | Checked now | Fixable |
| --- | --- | --- | --- | --- |
| `anchors` | error | error | not yet | no |
| `braces` | error | warning | yes: [[braces]] | partial |
| `brackets` | error | warning | yes: [[brackets]] | partial |
| `colons` | error | warning | yes: [[colons]] | yes |
| `commas` | error | warning | yes: [[commas]] | yes |
| `comments` | warning | disabled | yes: [[comments]] | yes |
| `comments-indentation` | warning | disabled | yes: [[comments-indentation]] | yes |
| `document-end` | disabled | disabled | yes: [[document-end]] | partial |
| `document-start` | warning | disabled | yes: [[document-start]] | partial |
| `empty-lines` | error | warning | yes: [[empty-lines]] | partial |
| `empty-values` | disabled | disabled | not yet | no |
| `float-values` | disabled | disabled | not yet | no |
| `hyphens` | error | warning | yes: [[hyphens]] | yes |
| `indentation` | error | warning | yes: [[indentation]] | no |
| `key-duplicates` | error | error | not yet | no |
| `key-ordering` | disabled | disabled | not yet | no |
| `line-length` | error | warning | yes: [[line-length]] | partial |
| `new-line-at-end-of-file` | error | error | yes: [[new-line-at-end-of-file]] | yes |
| `new-lines` | error | error | yes: [[new-lines]] | yes |
| `octal-values` | disabled | disabled | not yet | no |
| `quoted-strings` | disabled | disabled | not yet | no |
| `trailing-spaces` | error | error | yes: [[trailing-spaces]] | partial |
| `truthy` | warning | disabled | not yet | no |

**Fixable.** `yamllint --fix` repairs the problems of a rule when the column
says `yes`, and repairs most of them when it says `partial`; each rule card
says what is left. A rule that is not checked yet has nothing to fix. See
[[fixing]].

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
