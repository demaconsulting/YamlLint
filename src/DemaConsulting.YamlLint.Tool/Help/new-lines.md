---
title: new-lines
summary: Rule new-lines. Reports a line break that is not the configured type.
aliases:
  - line-endings
  - crlf
  - windows
tags:
  - reference
  - rule
order: 13
see-also:
  - fixing
  - rules
  - configuration
  - new-line-at-end-of-file
examples:
  - name: file
    kind: source
    language: yaml
    save-as: unix-lines.yaml
    description: An ordinary file; the runner saves it with line feeds (LF).
    content: |
      ---
      name: demo
      items:
        - one
  - name: config-dos
    kind: source
    language: yaml
    save-as: dos.yaml
    description: A configuration that wants Windows line breaks (CRLF).
    content: |
      extends: default
      rules:
        new-lines:
          type: dos
  - name: check-bad
    kind: command
    language: shell
    description: The LF file fails the dos setting. The problem is at line 1, column 4. Exits 1.
    content: '{{tool}} -c dos.yaml unix-lines.yaml'
    exit: 1
    expect: 'wrong new line character: expected \r\n'
  - name: config-unix
    kind: source
    language: yaml
    save-as: unix.yaml
    description: The corrected configuration; type unix is also the default.
    content: |
      extends: default
      rules:
        new-lines:
          type: unix
  - name: check-good
    kind: command
    language: shell
    description: The LF file passes the unix setting. Exits 0 and prints nothing.
    content: '{{tool}} -c unix.yaml unix-lines.yaml'
  - name: check-default
    kind: command
    language: shell
    description: The default setting is unix, so the same file passes with no configuration. Exits 0.
    content: '{{tool}} -d default unix-lines.yaml'
---
Rule `new-lines` reports a line break that is not the one the setting asks
for. The rule is an error in the `default` and `relaxed` presets.

**Reported as** `wrong new line character: expected \n` (or `\r\n`) at the
first line with a wrong line break, at the column after its last character.
It reports one problem for a file, not one for each line. A file with no line
break at all passes.

**Fixable:** yes. `yamllint --fix` replaces every wrong line break with the
wanted one, so it converts a file with Windows line endings (CRLF) to LF under
the default `unix`. Apart from this rule, a fix keeps the line endings of a
file. See [[fixing]].

| Option | Default | Meaning |
| --- | --- | --- |
| `type` | `unix` | `unix` wants `\n`, `dos` wants `\r\n`, `platform` the one of the OS. |

`platform` wants `\r\n` on Windows and `\n` on Linux and macOS, so a result
can differ between machines; prefer `unix` or `dos` in shared projects.

**Valid values.** `type` must be exactly `unix`, `dos`, or `platform`
(lower case). Any other value, such as `windows`, `CRLF`, or a number, is an
error (`option "type" must be one of: unix, dos, platform`). Option names are
case-sensitive, and an unknown name is an error.

**Failing YAML.** Any file whose line breaks differ from `type`. With
`type: dos` (the config of `config-dos`) a normal LF file such as this one
fails:

```yaml
name: demo
items:
  - one
```

**Corrected YAML.** Keep the text and change the setting back to
`type: unix` (the config of `config-unix`), or convert the line breaks.

**How to fix.**

1. Run `yamllint --fix`, which converts the file to the wanted line break.
   Other tools do it too: `dos2unix file.yaml`, or
   `sed -i 's/\r$//' file.yaml` for LF; `unix2dos file.yaml` for CRLF.
2. Keep Git from changing them on checkout: put `*.yaml text eol=lf` in
   `.gitattributes`, or set `core.autocrlf` to `input` on Windows.
3. If the project really uses CRLF, set `type: dos` under `new-lines:`.
4. To switch the rule off, set `new-lines: disable` under `rules:`.

To skip one file, put `# yamllint disable-file` on its first line. See
[[rules]], [[configuration]], and [[new-line-at-end-of-file]].
