---
title: commas
summary: Rule commas. Limits the spaces before and after the commas of flow collections.
aliases:
  - comma-spacing
tags:
  - reference
  - rule
order: 18
see-also:
  - rules
  - configuration
  - directives
examples:
  - name: bad
    kind: source
    language: yaml
    save-as: spaced-commas.yaml
    description: A flow sequence with a space before a comma and no space after another.
    content: |
      ---
      ports: [80 , 443,8080]
  - name: check-bad
    kind: command
    language: shell
    description: Lint the file. The problems are at 2:11 and at 2:18. Exits 1.
    content: '{{tool}} spaced-commas.yaml'
    exit: 1
    expect: 'too many spaces before comma'
  - name: good
    kind: source
    language: yaml
    save-as: tight-commas.yaml
    description: The same text with no space before a comma and one space after it.
    content: |
      ---
      ports: [80, 443, 8080]
  - name: check-good
    kind: command
    language: shell
    description: Lint the corrected file. Exits 0 and prints nothing.
    content: '{{tool}} tight-commas.yaml'
  - name: aligned
    kind: source
    language: yaml
    save-as: aligned.yaml
    description: A flow sequence whose entries are aligned in columns.
    content: |
      ---
      matrix: [1,   22,  333]
  - name: check-aligned
    kind: command
    language: shell
    description: The aligned entries are reported with the default options. Exits 1.
    content: '{{tool}} aligned.yaml'
    exit: 1
    expect: 'too many spaces after comma'
  - name: config-aligned
    kind: source
    language: yaml
    save-as: allow-aligned.yaml
    description: A configuration that accepts up to three spaces after a comma. Save it as .yamllint.yaml to use it.
    content: |
      ---
      extends: default
      rules:
        commas:
          max-spaces-after: 3
  - name: check-config-aligned
    kind: command
    language: shell
    description: With up to three spaces allowed, the aligned entries pass. Exits 0.
    content: '{{tool}} -c allow-aligned.yaml aligned.yaml'
---
Rule `commas` counts the characters between an entry of a flow collection (a
`[...]` sequence or a `{...}` mapping) and the comma that follows it, and
between the comma and the next entry. A comma that starts or ends a line has
no neighbor on its line, so it is never reported. A comma before a closing
bracket or brace is checked against it (`[a,   ]`). It is an error in the
`default` preset and a warning in the `relaxed` preset, with the default
options.

**Reported as** `too many spaces before comma` or `too many spaces after
comma` at the last space, which is the character just before the comma or the
next entry, and `too few spaces after comma` at the first character of the
next entry. Columns count characters (Unicode code points).

**Fixable:** yes. `yamllint --fix` sets the spaces around each comma, and moves
a comma that starts a line to the end of the entry before it. See [[fixing]].

| Option | Default | Meaning |
| --- | --- | --- |
| `max-spaces-before` | `0` | Most spaces allowed between an entry and its comma. `-1` switches the check off. |
| `min-spaces-after` | `1` | Fewest spaces allowed after a comma. `-1` switches the check off. |
| `max-spaces-after` | `1` | Most spaces allowed after a comma. `-1` switches the check off. |

**Valid values.** All options are unquoted whole numbers from -1 to
2147483647. A number below -1, a fraction, a quoted number, or text is an error
(`option "min-spaces-after" must be a whole number at least -1`). Option
names are case-sensitive, and an unknown name is an error. A configuration
with a bad option is rejected with its position, and nothing is linted.

A file with a syntax error is checked up to the error. The rule does not see
text that the YAML scanner could not read; fix the syntax problem first (see
[[syntax]]).

**Failing YAML** (from `bad`; the problems are at line 2, column 11 and at
line 2, column 18):

```yaml
---
ports: [80 , 443,8080]
```

**Corrected YAML.** Put each comma right after its entry and one space after
the comma (from `good`):

```yaml
---
ports: [80, 443, 8080]
```

**How to fix.**

1. Run `yamllint --fix`, or remove the space before the comma and put exactly
   one space after it by hand.
2. If your files align entries in columns, allow a larger number for the whole
   project (the configuration of `config-aligned`), or switch the upper limit
   off:

```yaml
rules:
  commas:
    max-spaces-after: -1
```

3. To skip the check for one line, put `# yamllint disable-line
   rule:commas` on the line above it, or at its end. To skip the rule
   everywhere use `commas: disable`.

See [[rules]], [[configuration]], and [[directives]].
