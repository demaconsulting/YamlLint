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
`yamllint help RULE` explains it. All 23 rules report problems, and each has
a card:

```shell
{{tool}} help line-length
{{tool}} help --tag rule
```

Each rule has a level, `error` or `warning`, and some rules have options. The
presets `default` and `relaxed` set them (more in [[configuration]]).
`syntax` is not one of the 23 rules. It reports YAML that cannot be parsed,
and it is always on (more in [[syntax]]).

## Levels and fixes

Each rule, with its level under `extends: default` and under
`extends: relaxed` (`disabled` means that the preset leaves the rule off),
and whether --fix fixes it:

- anchors: default error, relaxed error, fixable partial.
- braces: default error, relaxed warning, fixable partial.
- brackets: default error, relaxed warning, fixable partial.
- colons: default error, relaxed warning, fixable yes.
- commas: default error, relaxed warning, fixable yes.
- comments: default warning, relaxed disabled, fixable yes.
- comments-indentation: default warning, relaxed disabled, fixable yes.
- document-end: default disabled, relaxed disabled, fixable partial.
- document-start: default warning, relaxed disabled, fixable partial.
- empty-lines: default error, relaxed warning, fixable partial.
- empty-values: default disabled, relaxed disabled, fixable partial.
- float-values: default disabled, relaxed disabled, fixable unsafe.
- hyphens: default error, relaxed warning, fixable yes.
- indentation: default error, relaxed warning, fixable partial.
- key-duplicates: default error, relaxed error, fixable no.
- key-ordering: default disabled, relaxed disabled, fixable unsafe.
- line-length: default error, relaxed warning, fixable partial.
- new-line-at-end-of-file: default error, relaxed error, fixable partial.
- new-lines: default error, relaxed error, fixable yes.
- octal-values: default disabled, relaxed disabled, fixable unsafe.
- quoted-strings: default disabled, relaxed disabled, fixable partial.
- trailing-spaces: default error, relaxed error, fixable partial.
- truthy: default warning, relaxed disabled, fixable unsafe.

`yamllint --fix` repairs the formatting problems of a rule when it says
`yes`, and most of them when it says `partial`; each rule card says what is
left. The rule `indentation` says `partial`: it re-indents the lines it can
move safely and leaves the rest reported. `unsafe` means that the fix changes
how a value is written or the order of keys, so it runs only with
--fix --unsafe-fixes. `no` means that you resolve the problem by hand: a
repeated key (`key-duplicates`) is never fixed, because every fix deletes
data. --fix never changes a value (more in [[fixing]]).

## How to change a rule

1. Put a file `.yamllint.yaml` in the folder where you run the tool, or in a
   parent folder. For one run, use -c FILE, or -d with YAML text.
2. Turn a rule off with `RULE: disable` under `rules:`. Turn it on with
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
   `# yamllint disable-line rule:line-length` in the file (more in
   [[directives]]).

An unknown rule name in the configuration is an error with a suggestion.
Change one thing at a time: run the tool again after each change (the effect
of turning a rule off: [[#check-on]], [[#check-off]]).
