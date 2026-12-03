---
title: Rules
summary: All 23 yamllint rules, whether --fix fixes them, and how to turn rules off.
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

**Checked now.** All 23 rules report problems, and each has a card:

- `anchors`, `braces`, `brackets`, `colons`, `commas`, `comments`,
  `comments-indentation`, `document-end`, `document-start`, `empty-lines`,
  `empty-values`, `float-values`, `hyphens`, `indentation`, `key-duplicates`,
  `key-ordering`, `line-length`, `new-line-at-end-of-file`, `new-lines`,
  `octal-values`, `quoted-strings`, `trailing-spaces`, and `truthy`.
- `syntax` is not one of the 23 rules. It reports YAML that cannot be
  parsed, and it is always on; see [[syntax]].

**Levels in the presets.** `extends: default` enables the rules of the table
at the level in the column `default`, and `extends: relaxed` at the level in
the column `relaxed`; `disabled` means that the preset leaves the rule off.

| Rule | Level in `default` | Level in `relaxed` | Checked now | Fixable |
| --- | --- | --- | --- | --- |
| `anchors` | error | error | yes: [[anchors]] | partial |
| `braces` | error | warning | yes: [[braces]] | partial |
| `brackets` | error | warning | yes: [[brackets]] | partial |
| `colons` | error | warning | yes: [[colons]] | yes |
| `commas` | error | warning | yes: [[commas]] | yes |
| `comments` | warning | disabled | yes: [[comments]] | yes |
| `comments-indentation` | warning | disabled | yes: [[comments-indentation]] | yes |
| `document-end` | disabled | disabled | yes: [[document-end]] | partial |
| `document-start` | warning | disabled | yes: [[document-start]] | partial |
| `empty-lines` | error | warning | yes: [[empty-lines]] | yes |
| `empty-values` | disabled | disabled | yes: [[empty-values]] | partial |
| `float-values` | disabled | disabled | yes: [[float-values]] | unsafe |
| `hyphens` | error | warning | yes: [[hyphens]] | yes |
| `indentation` | error | warning | yes: [[indentation]] | partial |
| `key-duplicates` | error | error | yes: [[key-duplicates]] | no |
| `key-ordering` | disabled | disabled | yes: [[key-ordering]] | unsafe |
| `line-length` | error | warning | yes: [[line-length]] | partial |
| `new-line-at-end-of-file` | error | error | yes: [[new-line-at-end-of-file]] | yes |
| `new-lines` | error | error | yes: [[new-lines]] | yes |
| `octal-values` | disabled | disabled | yes: [[octal-values]] | unsafe |
| `quoted-strings` | disabled | disabled | yes: [[quoted-strings]] | partial |
| `trailing-spaces` | error | error | yes: [[trailing-spaces]] | partial |
| `truthy` | warning | disabled | yes: [[truthy]] | unsafe |

**Fixable.** `yamllint --fix` repairs the formatting problems of a rule when
the column says `yes`, and most of them when it says `partial`; each rule card
says what is left. The rule `indentation` says `partial`: it re-indents the
lines it can move safely and leaves the rest reported. `unsafe` means that the
fix changes how a value is written or the order of keys, so it runs only with
`--fix --unsafe-fixes`. `no` means that you resolve the problem by hand: a
repeated key (`key-duplicates`) is never fixed, because every fix deletes data.
`--fix` never changes a value. See [[fixing]].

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
