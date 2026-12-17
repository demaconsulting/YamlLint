---
title: trailing-spaces
summary: Rule trailing-spaces. Reports spaces and tabs at the end of a line.
aliases:
  - trailing-whitespace
tags:
  - reference
  - rule
order: 11
see-also:
  - rules
  - configuration
  - directives
examples:
  - name: bad
    kind: source
    language: yaml
    file: trailing-spaces/spaces.txt
    save-as: spaces.yaml
    description: A file whose second line ends with three spaces after demo.
  - name: check-bad
    kind: command
    language: shell
    description: Lint it. The problem is at line 2, column 11, the first trailing space. Exits 1.
    content: '{{tool}} spaces.yaml'
    exit: 1
    expect: '2:11'
  - name: good
    kind: source
    language: yaml
    save-as: clean.yaml
    description: The same file without the trailing spaces.
    content: |
      ---
      name: demo
      items:
        - one
        - two
  - name: check-good
    kind: command
    language: shell
    description: Lint the corrected file. Exits 0 and prints nothing.
    content: '{{tool}} clean.yaml'
  - name: config-off
    kind: source
    language: yaml
    save-as: no-trailing-check.yaml
    description: A configuration that turns the rule off. Save it as .yamllint.yaml to use it.
    content: |
      ---
      extends: default
      rules:
        trailing-spaces: disable
  - name: check-off
    kind: command
    language: shell
    description: With the rule disabled the first file passes. Exits 0.
    content: '{{tool}} -c no-trailing-check.yaml spaces.yaml'
---
Rule `trailing-spaces` reports a line that ends with one or more spaces or
tabs. A line that holds only spaces or tabs is reported too, and the whole
run is the trailing part. The `\r` of a Windows line ending is not a trailing
space. The rule is an error in the `default` and `relaxed` presets.

## Reported as

`trailing spaces` at the line and at the column of the first trailing
character: `name: demo` followed by three spaces, after the line `---`, is
`2:11`. The text below looks clean; line 2 ends with three spaces after
`demo`. Print the file with `yamllint help trailing-spaces --example bad`:

```yaml
---
name: demo
items:
  - one
  - two
```

## How to fix

Fixable: partial. `yamllint --fix` removes the spaces and tabs. In a block
scalar (`|` or `>`) the spaces of a text line are part of the value, so the
fix never changes how the scalar is written: it leaves that line as it is,
keeps the block scalar a block scalar, and the problem stays reported with
`not fixed (trailing-spaces): ...` and a reason. A line of spaces that is not
longer than the indentation of the scalar is an empty line, and the spaces
after the header of the scalar are not part of the value; the fix deletes both
(more in [[fixing]]).

By hand:

1. Remove the spaces and tabs at the end of the reported line, so that
   nothing follows `demo` (full file: [[#good]]). Other ways to fix a whole
   file are `sed -i 's/[[:space:]]*$//' file.yaml` on Linux and macOS, or
   `(Get-Content file.yaml) -replace '\s+$' | Set-Content file.yaml` in
   PowerShell. Set your editor to trim trailing whitespace on save.
2. A block scalar (`|` or `>`) whose value needs the spaces keeps them: the
   fix does not change it and the problem stays reported. Remove the spaces
   by hand when the value does not need them, or switch the rule off around
   that block:

   ```yaml
   # yamllint disable rule:trailing-spaces
   text: |
     keeps its trailing spaces
   # yamllint enable rule:trailing-spaces
   ```

   A directive comment cannot sit inside a block scalar, because it would
   become part of the text; put it above the key as shown.

3. To switch the rule off for the project, set `trailing-spaces: disable`
   under `rules:` in `.yamllint.yaml` (full file: [[#config-off]]).

## Options

None. A configuration that gives this rule an option is an error.
