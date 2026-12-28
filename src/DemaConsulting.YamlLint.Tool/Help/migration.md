---
title: Migrating from Python yamllint and yamlfix
summary: Move from Python yamllint and yamlfix; what stays and what differs.
aliases:
  - migrate
  - python
  - yamlfix
tags:
  - tutorial
order: 28
see-also:
  - configuration
  - fixing
  - new-lines
  - output-formats
  - command-line
---
This tool replaces the Python programs `yamllint` and `yamlfix` in a
repository. Your configuration is read as it is, and `yamllint --fix .`
takes the place of `yamlfix`. With the tool installed as a local tool (more
in [[getting-started]]):

```shell
pip uninstall yamllint
dotnet yamllint --fix --dry-run .
dotnet yamllint --fix .
```

The Python `yamllint` package installs the command `yamllint`, as does this
tool, but `yamlfix` is a separate program with its own command. So that the
two `yamllint` commands do not clash, remove the Python linter
(`pip uninstall yamllint`; add `yamlfix` if you drop it too) or call this
tool explicitly with `dotnet yamllint`.

## Configuration

`.yamllint`, `.yamllint.yaml`, and `.yamllint.yml` are found the same way,
with the same keys, the same 23 rule names, options, and defaults, and the
same `# yamllint` directives. The `ignore` patterns work like a `.gitignore`
file. As in Python, a word that YAML 1.1 reads as a boolean must be quoted
where text is needed, so `allowed-values: ['on', 'off']` and not `[on, off]`
(more in [[configuration]]).

## Fixing

Run `yamllint --fix .` instead of `yamlfix`. It does not reformat everything
in its own style: it fixes the formatting problems that your configuration
reports, so the fixed file then lints clean with the same rules, except for
the problems that need your decision. --fix --dry-run shows a diff and exits
1 when a file would change, which suits a CI check (more in [[fixing]]).

Fixing never changes a value by default. yamlfix rewrites truthy words and
other values on its own. Here --fix fixes formatting only; the rewrites of
`truthy` (`yes` to `true`), `octal-values`, `float-values`, and the sorting
of `key-ordering` run only when you add --unsafe-fixes. A repeated key
(`key-duplicates`) is never fixed: resolve it by hand.

Fixing is safer. After every pass the tool loads the YAML both as YAML 1.1
(like yamllint) and as YAML 1.2 and compares the data with the data before. A
fix that would change what the file means is refused and reported as
`not fixed`, and a file with a syntax error is never changed. The unsafe
fixes may change only what their rule declares.

## Line endings

--fix keeps the line endings of a file, with one exception: the fix of the
`new-lines` rule converts them to the type that the rule wants, `unix` (LF)
by default. A repository with Windows line endings (CRLF) should set
`type: dos` under `new-lines`, or disable the rule, before running --fix
(more in [[new-lines]]).

## Report format

The default `-f auto` is `github` annotations under GitHub Actions and
`standard` elsewhere, so `-f github` is no longer needed in a workflow. There
is no colored format, and `-f json` is added (more in [[output-formats]]).

## Stricter than PyYAML

A multi-line double-quoted string whose continuation lines are indented no
more than the key that owns it is a `syntax` error here, although PyYAML
accepts it:

```yaml
key:
  child: "first line
  continued"
```

YAML 1.2 requires the continuation lines to be indented more than the key
(yaml-test-suite case QB6E), and --fix never changes a file with a syntax
error. Indent the continuation lines further (3 spaces or more here), or use
a block scalar (`|` or `>`). The error reads
`continuation line of a quoted scalar must be indented more than its key`
(more in [[syntax]]).

The parser follows YAML 1.2 and makes no exceptions, so these layouts, which
PyYAML accepts, are `syntax` errors too:

- A flow collection (`[` or `{`) whose content or closing bracket is at or left
  of the indentation of its key: `args: [` / `"x"` / `]`. Indent the lines
  more than the key.
- A single-quoted string whose continuation lines are not indented.
- A comment glued to a token: `{a: 1}# note`. Write a space before the `#`.
- An alias key written `*a:`. Write `*a :`.
- The characters `!`, `,`, `[` and `]` in a tag, and the tag `!!` alone.
- A control character such as NUL, the vertical tab, or the form feed.

The user guide names the production of YAML 1.2 that makes each one invalid.

## Not supported

Reading YAML from standard input (`-`), the `YAMLLINT_CONFIG_FILE` variable,
the user-level configuration file, and the `locale` option (every option:
[[command-line]]).
