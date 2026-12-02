---
title: Fixable rules
summary: Which rules --fix repairs, and what it leaves for you.
tags:
  - reference
see-also:
  - rules
  - fixing
examples:
  - name: two-documents
    kind: source
    language: yaml
    save-as: two.yaml
    description: Two documents. The marker between them is what separates them.
    content: |
      ---
      a: 1
      ---
      b: 2
  - name: refused
    kind: command
    language: shell
    description: With the marker forbidden, the first one is removed. The second is refused, because without it the file would load as one document. Exits 0, because the problem that remains is a warning.
    content: '{{tool}} --fix -d "{extends: default, rules: {document-start: {present: false}}}" two.yaml'
    expect: 'not fixed (document-start)'
---
Each rule card has a line `Fixable` with `yes`, `partial`, or `no`; so has the
table in [[rules]].

| Rule | Fixable | What is left for you |
| --- | --- | --- |
| `trailing-spaces` | partial | The lines of a block scalar. |
| `line-length` | partial | Long keys, aliases, anchors, tags, list items, URLs. |
| `new-line-at-end-of-file` | yes | |
| `new-lines` | yes | |
| `empty-lines` | partial | Blank lines inside a multi-line scalar. |
| `document-start` | partial | A marker that separates documents. |
| `document-end` | partial | A marker that cannot go without changing the data. |
| `colons` | yes | |
| `commas` | yes | |
| `hyphens` | yes | |
| `braces` | partial | A mapping that `forbid` rejects. |
| `brackets` | partial | A sequence that `forbid` rejects. |
| `comments` | yes | |
| `comments-indentation` | yes | |
| `truthy` | yes | |
| `octal-values` | partial | A number in a document with `%YAML 1.2`. |
| `float-values` | partial | `.nan`, `.inf`, and numbers that a YAML 1.1 loader reads as text, such as `1e3`. |
| `empty-values` | partial | The key of `{key:}`. |
| `key-duplicates` | partial | Keys that load differently (`1` and `"1"`), and repeated merge keys. |
| `key-ordering` | partial | A mapping that cannot be sorted without putting an alias before its anchor. |
| `quoted-strings` | partial | A value that the allowed quotes cannot hold, or that loaders read differently. |
| `anchors` | partial | An undeclared alias, and names that loaders read differently. |
| `syntax` | no | Everything: a syntax error is never fixed. |

**Refused fixes.** A fix that would change what the file loads to is not
applied. It is a note on standard error, such as
`two.yaml:2:1: not fixed (document-start): ...`, and the problem stays in the
report, so that the exit code follows it. The file from
[[#two-documents]]
is such a case; the command from
[[#refused]]
removes the first marker and refuses the second.

**Not yet fixable.** The rule `indentation` is checked (see [[rules]]) but not
yet fixed: `yamllint --fix` leaves its problems in the file and reports them,
and `yamllint help indentation` says how to fix them by hand. It will get a fix
in a later version, with the same promise: the data stays the same.

**Key order.** The rule `key-ordering` changes the order of the keys of a
mapping, which is the one change that `--fix` makes to what a file loads to;
the order of the keys is not data for a loader. A mapping that cannot be
sorted without breaking an alias is left alone and reported as refused.

**Good practice.** Commit your files first, run `yamllint --fix --dry-run` to
see the change, run `yamllint --fix`, and review the diff. Then lint again;
what remains needs your decision, and `yamllint help <rule>` says how. The
self-test of `yamllint --validate` proves that fixing works; see
[[self-validation]].
