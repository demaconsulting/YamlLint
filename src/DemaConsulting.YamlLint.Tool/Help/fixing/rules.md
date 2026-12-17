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
Each rule card says `Fixable:` with `yes`, `partial`, `unsafe`, or `no`, and
the list of rules gives the same word (more in [[rules]]). `yes` and
`partial` rules are fixed by
plain --fix, because their fixes change formatting only and keep what the
file loads to under YAML 1.1 and under YAML 1.2. `unsafe` rules are fixed only
with --fix --unsafe-fixes; `no` rules are never fixed.

## What is left for you

The `yes` rules are `new-lines`, `colons`, `commas`, `hyphens`, `comments`,
and `comments-indentation`. For the others:

- trailing-spaces (partial): The spaces that end a text line of a block scalar, and white space that is part of a
  multi-line scalar; they are data (reported with a note).
- empty-lines (partial): Blank lines inside a block scalar, kept at its end by `+`, or inside a multi-line scalar; they
  are data (reported with a note).
- new-line-at-end-of-file (partial): The missing final line break of a block scalar `|`, `>`, `|+`, or `>+` at the end
  of the file; it is part of the value (reported with a note).
- line-length (partial): Literal blocks, keys, long words, lines with a comment behind them, aliases, anchors, tags.
- document-start (partial): A marker that separates documents.
- document-end (partial): A marker that cannot go without changing the data.
- braces (partial): A mapping that `forbid` rejects.
- brackets (partial): A sequence that `forbid` rejects.
- indentation (partial): A line of a block scalar that is indented differently from the first line.
- truthy (unsafe): `yes` becomes `true`, which is text for YAML 1.2. Only with --unsafe-fixes.
- octal-values (unsafe): `010` becomes `8`. Only with --unsafe-fixes; not in a `%YAML 1.2` document.
- float-values (unsafe): `.5` becomes `0.5`. Only with --unsafe-fixes; not `.nan`, `.inf`, or `1e3`.
- empty-values (partial): The key of `{key:}`.
- key-duplicates (no): Never: every fix deletes or merges data. Resolve it by hand.
- key-ordering (unsafe): Only with --unsafe-fixes; not when an alias would come before its anchor.
- quoted-strings (partial): A value that the allowed quotes cannot hold, or that loaders read differently.
- anchors (partial): An undeclared alias, and names that loaders read differently.
- syntax (no): Everything: a syntax error is never fixed.

## Refused fixes

A fix that would change what the file loads to is not applied. It is a note
on standard error, such as `two.yaml:2:1: not fixed (document-start): ...`,
and the problem stays in the report, so that the exit code follows it. With
the marker between two documents forbidden, the fix removes the first marker
and refuses the second (full file: [[#two-documents]]):

```shell
{{tool}} --fix -d "{extends: default, rules: {document-start: {present: false}}}" two.yaml
```

## Unsafe fixes

The fixes of `truthy`, `octal-values`, `float-values`, and `key-ordering`
change how a value is written or the order of the keys of a mapping, so --fix
does not run them, and it does not let `line-length` fold a quoted value with
line breaks into a folded block. --fix --unsafe-fixes runs them, and still
guards each one:
it may change only what its rule declares (the YAML 1.2 reading of a
rewritten value, or the order of keys) and nothing else. Review the diff, or
use --dry-run, first. The rule `key-duplicates` has no fix at all, with or
without the option.

## Good practice

Commit your files first, run `yamllint --fix --dry-run` to see the change,
run `yamllint --fix`, and review the diff. Then lint again; what remains
needs your decision, and `yamllint help RULE` says how. The self-test of
`yamllint --validate` proves that fixing works (more in [[self-validation]]).
