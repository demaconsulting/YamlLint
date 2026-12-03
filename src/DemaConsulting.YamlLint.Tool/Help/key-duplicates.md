---
title: key-duplicates
summary: Rule key-duplicates. Forbids a key that appears twice in one mapping.
aliases:
  - duplicate-keys
  - duplicated-keys
tags:
  - reference
  - rule
order: 25
see-also:
  - rules
  - configuration
  - key-ordering
examples:
  - name: bad
    kind: source
    language: yaml
    save-as: duplicate.yaml
    description: A mapping that has the key name twice.
    content: |
      ---
      name: demo
      port: 80
      name: other
  - name: check-bad
    kind: command
    language: shell
    description: Lint the file. The problem is at 4:1. Exits 1.
    content: '{{tool}} duplicate.yaml'
    exit: 1
    expect: 'duplication of key "name" in mapping'
  - name: good
    kind: source
    language: yaml
    save-as: unique.yaml
    description: The second key has its own name.
    content: |
      ---
      name: demo
      port: 80
      title: other
  - name: check-good
    kind: command
    language: shell
    description: Lint the corrected file. Exits 0 and prints nothing.
    content: '{{tool}} unique.yaml'
  - name: merged
    kind: source
    language: yaml
    save-as: merged.yaml
    description: A mapping that merges two anchored mappings with two merge keys.
    content: |
      ---
      base: &base
        a: 1
      other: &other
        b: 2
      merged:
        <<: *base
        <<: *other
  - name: config-merge
    kind: source
    language: yaml
    save-as: no-double-merge.yaml
    description: A configuration that also forbids a repeated merge key. Save it as .yamllint.yaml to use it.
    content: |
      ---
      extends: default
      rules:
        key-duplicates:
          forbid-duplicated-merge-keys: true
  - name: check-merge
    kind: command
    language: shell
    description: With the option on, the second merge key is reported at 8:3. Exits 1.
    content: '{{tool}} -c no-double-merge.yaml merged.yaml'
    exit: 1
    expect: 'duplication of key "<<" in mapping'
  - name: check-default
    kind: command
    language: shell
    description: By default a repeated merge key is allowed, so the same file passes. Exits 0.
    content: '{{tool}} merged.yaml'
---
Rule `key-duplicates` reports a key that a mapping has more than once, in a
block mapping or in a flow mapping (`{a: 1, a: 2}`). Most loaders keep only
the last value, so the earlier value is lost without a warning. It is an
error in the `default` and `relaxed` presets.

Keys are compared by their value, not by how they are written: `a`, `"a"`,
`'a'`, and an explicit key (`? a`) are the same key, and so are `1` and
`"1"`, but `1` and `01` are different keys. A key
that has an anchor or a tag, an alias, or a collection is not compared. The
key-value pairs inside a flow sequence (`[a: 1, a: 2]`) are not a mapping and
are not checked. The merge key `<<` may be repeated unless the option below
is on.

**Reported as** `duplication of key "name" in mapping` at the first character
of the key that repeats. Columns count characters (Unicode code points).

| Option | Default | Meaning |
| --- | --- | --- |
| `forbid-duplicated-merge-keys` | `false` | Also report a merge key `<<` that a mapping has more than once. |

**Valid values.** `forbid-duplicated-merge-keys` is `true` or `false`,
unquoted; a quoted word, a number, or a list is an error (`option
"forbid-duplicated-merge-keys" must be true or false`). Option names are
case-sensitive, and an unknown name is an error. A configuration with a bad
option is rejected with its position, and nothing is linted.

**Fixable:** no. `yamllint --fix` never changes a repeated key, with or without
`--unsafe-fixes`: every way to resolve it (delete one entry, merge the values,
rename a key) changes the data, and only the author knows which value is meant.
A fix that deleted the earlier entry would lose its value without a word. The
problem stays reported until you resolve it by hand. See [[fixing]].

A file with a syntax error is checked up to the error. The rule does not see
text that the YAML scanner could not read; fix the syntax problem first (see
[[syntax]]).

**Failing YAML** (from `bad`; the problem is at line 4, column 1):

```yaml
---
name: demo
port: 80
name: other
```

**Corrected YAML.** Give each key its own name, or remove the entry that
loaders ignore (from `good`):

```yaml
---
name: demo
port: 80
title: other
```

**How to fix.** `yamllint --fix` does not fix this rule; resolve it by hand:

1. Decide which value is meant, and delete the other entry, or rename it.
2. For repeated merge keys, merge a list of anchors in one entry
   (`<<: [*base, *other]`).
3. To skip one finding, write `# yamllint disable-line rule:key-duplicates`
   above the line that is reported.

See [[rules]], [[configuration]], and [[key-ordering]].
