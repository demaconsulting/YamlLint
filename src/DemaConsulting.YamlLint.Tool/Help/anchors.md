---
title: anchors
summary: Rule anchors. Reports undeclared aliases, repeated anchors, and unused anchors.
aliases:
  - aliases
  - anchor-check
tags:
  - reference
  - rule
order: 24
see-also:
  - rules
  - configuration
  - key-duplicates
examples:
  - name: bad
    kind: source
    language: yaml
    save-as: undeclared.yaml
    description: A document with an alias whose anchor is never declared.
    content: |
      ---
      base: &base
        name: demo
      copy: *missing
  - name: check-bad
    kind: command
    language: shell
    description: Lint the file. The problem is at 4:7. Exits 1.
    content: '{{tool}} undeclared.yaml'
    exit: 1
    expect: 'found undeclared alias "missing"'
  - name: good
    kind: source
    language: yaml
    save-as: declared.yaml
    description: The alias refers to the anchor that the document declares.
    content: |
      ---
      base: &base
        name: demo
      copy: *base
  - name: check-good
    kind: command
    language: shell
    description: Lint the corrected file. Exits 0 and prints nothing.
    content: '{{tool}} declared.yaml'
  - name: repeated
    kind: source
    language: yaml
    save-as: repeated.yaml
    description: Two anchors with the same name, and an anchor that nothing uses.
    content: |
      ---
      first: &item one
      second: &item two
      third: *item
      spare: &spare unused
  - name: config-strict
    kind: source
    language: yaml
    save-as: strict-anchors.yaml
    description: A configuration that also forbids repeated and unused anchors. Save it as .yamllint.yaml to use it.
    content: |
      ---
      extends: default
      rules:
        anchors:
          forbid-undeclared-aliases: true
          forbid-duplicated-anchors: true
          forbid-unused-anchors: true
  - name: check-strict
    kind: command
    language: shell
    description: With the strict configuration, the repeated anchor is at 3:9, the unused one at 5:8. Exits 1.
    content: '{{tool}} -c strict-anchors.yaml repeated.yaml'
    exit: 1
    expect: 'found duplicated anchor "item"'
  - name: check-default
    kind: command
    language: shell
    description: The default options only check aliases, so the same file passes. Exits 0.
    content: '{{tool}} repeated.yaml'
---
Rule `anchors` checks the anchors (`&name`) and aliases (`*name`) of a YAML
document. An alias must refer to an anchor that is declared before it in the
same document; a document ends at the next `---` marker. It is an error in
the `default` and `relaxed` presets, with the default options, which check
aliases only.

**Reported as** `found undeclared alias "name"` at the asterisk of the alias,
`found duplicated anchor "name"` at the ampersand of an anchor whose name an
earlier anchor of the document already has, and `found unused anchor "name"`
at the ampersand of an anchor that no alias uses. When a name is declared
again, later aliases refer to the later anchor. An earlier anchor with the
same name is reported as duplicated only, and only the last anchor of a name
is reported as unused, which follows yamllint. The unused check needs the end
of the document, so it is skipped for the last document of a file that has a
syntax error that the scanner stops at. Columns count characters (Unicode
code points).

| Option | Default | Meaning |
| --- | --- | --- |
| `forbid-undeclared-aliases` | `true` | Report an alias whose anchor is not declared before it. |
| `forbid-duplicated-anchors` | `false` | Report an anchor whose name is already declared in the document. |
| `forbid-unused-anchors` | `false` | Report an anchor that no alias uses. |

**Valid values.** All options are `true` or `false`, unquoted; a quoted word,
a number, or a list is an error (`option "forbid-unused-anchors" must be true
or false`). Option names are case-sensitive, and an unknown name is an error.
A configuration with a bad option is rejected with its position, and nothing
is linted.

**Fixable:** partial. `yamllint --fix` renames a repeated anchor, and the aliases
that refer to it, to a new name (`x` becomes `x_2`), and removes an unused
anchor, without changing the data. An alias of an undeclared anchor is invalid
YAML data, so it cannot be fixed. See [[fixing]].

**Failing YAML** (from `bad`; the problem is at line 4, column 7):

```yaml
---
base: &base
  name: demo
copy: *missing
```

**Corrected YAML.** Refer to the anchor that the document declares (from
`good`):

```yaml
---
base: &base
  name: demo
copy: *base
```

**How to fix.** Run `yamllint --fix` for what the Fixable line above covers. To fix it by hand:

1. For an undeclared alias, declare the anchor before the alias, or correct
   the name. Anchors do not carry over to the next document.
2. For a repeated anchor, give each anchor its own name, and point the
   aliases at the right one.
3. For an unused anchor, remove the `&name`, or use it with `*name`.
4. To turn the stricter checks on, use the configuration of `config-strict`.
   To skip one finding, write `# yamllint disable-line rule:anchors` above
   the line that is reported.

See [[rules]], [[configuration]], and [[key-duplicates]].
