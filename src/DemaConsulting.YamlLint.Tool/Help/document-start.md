---
title: document-start
summary: Rule document-start. Requires, or forbids, the --- start marker.
aliases:
  - doc-start
tags:
  - reference
  - rule
order: 15
see-also:
  - rules
  - configuration
  - document-end
examples:
  - name: bad
    kind: source
    language: yaml
    save-as: no-marker.yaml
    description: A file that starts with content and has no document start marker.
    content: |
      name: demo
      items:
        - one
  - name: check-bad
    kind: command
    language: shell
    description: Lint it with --strict, as the rule is a warning. The problem is at 1:1. Exits 2.
    content: '{{tool}} --strict no-marker.yaml'
    exit: 2
    expect: 'missing document start "---"'
  - name: good
    kind: source
    language: yaml
    save-as: with-marker.yaml
    description: The same text after a line that holds only the marker ---.
    content: |
      ---
      name: demo
      items:
        - one
  - name: check-good
    kind: command
    language: shell
    description: Lint the corrected file. Exits 0 and prints nothing.
    content: '{{tool}} --strict with-marker.yaml'
  - name: config-forbid
    kind: source
    language: yaml
    save-as: forbid-marker.yaml
    description: A configuration that forbids the marker. Save it as .yamllint.yaml to use it.
    content: |
      ---
      extends: default
      rules:
        document-start:
          present: false
          level: error
  - name: check-forbid
    kind: command
    language: shell
    description: With the marker forbidden the corrected file is reported at line 1, column 1. Exits 1.
    content: '{{tool}} -c forbid-marker.yaml with-marker.yaml'
    exit: 1
    expect: 'found forbidden document start "---"'
  - name: config-off
    kind: source
    language: yaml
    save-as: no-marker-check.yaml
    description: A configuration that turns the rule off. Save it as .yamllint.yaml to use it.
    content: |
      ---
      extends: default
      rules:
        document-start: disable
  - name: check-off
    kind: command
    language: shell
    description: With the rule disabled the first file passes. Exits 0.
    content: '{{tool}} --strict -c no-marker-check.yaml no-marker.yaml'
---
Rule `document-start` checks the marker `---` that starts a YAML document.
With `present: true` (the default) every document must start with it; with
`present: false` the marker is not allowed. Text without any content, such as
an empty file or a file of only comments, passes. A document that starts with
a directive such as `%YAML 1.2` must have the marker after it, and that is
accepted. The rule is a warning in the `default` preset and off in the
`relaxed` preset.

**Reported as** `missing document start "---"` at column 1 of the line where
the content of the document starts (comments and blank lines before it do not
count), or `found forbidden document start "---"` at the position of the
marker. After a document end marker `...`, the next document needs its own
start marker, so the first line after it is reported.

**Fixable:** partial. `yamllint --fix` adds the `---` line before the content,
and removes a forbidden marker. A marker that separates two documents is not
removed, because the file would then load differently; it is reported as not
fixed. See [[fixing]].

| Option | Default | Meaning |
| --- | --- | --- |
| `present` | `true` | `true` requires the marker at the start of every document; `false` forbids it. |

**Valid values.** `present` is `true` or `false`, unquoted; a quoted word, a
number, or a list is an error (`option "present" must be true or false`).
Option names are case-sensitive, and an unknown name is an error. A
configuration with a bad option is rejected with its position, and nothing is
linted.

A file with a syntax error is checked up to the error. The marker rules do not
see text that the YAML scanner could not read; fix the syntax problem first
(see [[syntax]]).

**Failing YAML** (from `bad`; the problem is at line 1, column 1):

```yaml
name: demo
items:
  - one
```

**Corrected YAML.** Start the document with the marker, on a line of its own
(from `good`):

```yaml
---
name: demo
items:
  - one
```

**How to fix.**

1. Run `yamllint --fix`, or add a line with `---` before the first line of
   content of the document. For
   a file with several documents, put one before each of them.
2. If your files never use the marker, forbid it for the whole project instead
   (the configuration of `config-forbid`), or switch the rule off:

```yaml
rules:
  document-start: disable
```

3. To skip the check for one file, put `# yamllint disable-file` on its first
   line; to skip one finding, write `# yamllint disable-line
   rule:document-start` above the line that is reported.

See [[rules]], [[configuration]], and [[document-end]].
