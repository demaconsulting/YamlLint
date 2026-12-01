---
title: document-end
summary: Rule document-end. Requires, or forbids, the ... end marker.
aliases:
  - doc-end
tags:
  - reference
  - rule
order: 16
see-also:
  - rules
  - configuration
  - document-start
examples:
  - name: bad
    kind: source
    language: yaml
    save-as: no-end.yaml
    description: A document with a start marker and no document end marker.
    content: |
      ---
      name: demo
      items:
        - one
  - name: config-require
    kind: source
    language: yaml
    save-as: require-end.yaml
    description: A configuration that requires the end marker. Save it as .yamllint.yaml to use it.
    content: |
      ---
      extends: default
      rules:
        document-end:
          present: true
          level: error
  - name: check-bad
    kind: command
    language: shell
    description: Lint the file with that configuration. The problem is at line 4, the last line. Exits 1.
    content: '{{tool}} -c require-end.yaml no-end.yaml'
    exit: 1
    expect: 'missing document end "..."'
  - name: good
    kind: source
    language: yaml
    save-as: with-end.yaml
    description: The same text, followed by a line that holds only the marker ...
    content: |
      ---
      name: demo
      items:
        - one
      ...
  - name: check-good
    kind: command
    language: shell
    description: Lint the corrected file with the same configuration. Exits 0 and prints nothing.
    content: '{{tool}} -c require-end.yaml with-end.yaml'
  - name: config-forbid
    kind: source
    language: yaml
    save-as: forbid-end.yaml
    description: A configuration that forbids the end marker. Save it as .yamllint.yaml to use it.
    content: |
      ---
      extends: default
      rules:
        document-end:
          present: false
          level: error
  - name: check-forbid
    kind: command
    language: shell
    description: With the marker forbidden the corrected file is reported at line 5. Exits 1.
    content: '{{tool}} -c forbid-end.yaml with-end.yaml'
    exit: 1
    expect: 'found forbidden document end "..."'
  - name: check-default
    kind: command
    language: shell
    description: The rule is off in the default preset, so the first file passes. Exits 0.
    content: '{{tool}} no-end.yaml'
---
Rule `document-end` checks the marker `...` that ends a YAML document. With
`present: true` (the default value of the option) every document must end
with it; with `present: false` the marker is not allowed. A document is
missing its end marker when the next document starts with `---` right after
it, or when the file ends right after the document. Text without any content,
such as an empty file or a file of only comments, passes, and so does a
directive before a marker. The rule itself is off in the `default` and
`relaxed` presets: enable it with the configuration of `config-require`.

**Reported as** `missing document end "..."` at column 1 of the line of the
next start marker, or, at the end of the file, at column 1 of the last line of
the file (the line of its last line break; a file without any line break is
reported on line 1), or `found forbidden document end "..."` at the position
of the marker.

**Fixable:** partial. `yamllint --fix` adds the `...` line before the next `---`
or at the end of the file, and removes a forbidden marker. A marker that cannot
be removed without changing the data stays, and is reported as not fixed. See
[[fixing]].

| Option | Default | Meaning |
| --- | --- | --- |
| `present` | `true` | `true` requires the marker at the end of every document; `false` forbids it. |

**Valid values.** `present` is `true` or `false`, unquoted; a quoted word, a
number, or a list is an error (`option "present" must be true or false`).
Option names are case-sensitive, and an unknown name is an error. A
configuration with a bad option is rejected with its position, and nothing is
linted. The default value applies when the rule is turned on without options.

A file with a syntax error is checked up to the error, and the end of the file
is never reported for it, because the scanner did not reach it (see
[[syntax]]).

**Failing YAML** (from `bad`, with the rule required; the problem is at line
4):

```yaml
---
name: demo
items:
  - one
```

**Corrected YAML.** End the document with the marker, on a line of its own
(from `good`):

```yaml
---
name: demo
items:
  - one
...
```

**How to fix.**

1. Run `yamllint --fix`, or add a line with `...` at the end of each document,
   before the next `---` and at the end of the file.
2. If your files never use the marker, leave the rule off, which is the
   default, or forbid it with `present: false` (the configuration of
   `config-forbid`).
3. To turn the rule on for the project, set it under `rules:`:

```yaml
rules:
  document-end:
    present: true
```

4. To skip one finding, write `# yamllint disable-line rule:document-end`
   above the line that is reported.

See [[rules]], [[configuration]], and [[document-start]].
