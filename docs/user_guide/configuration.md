# Configuration

YamlLint reads the configuration format of Python's yamllint.

## Discovery

The tool chooses the configuration in this order:

1. `-c <file>` (`--config`): that file.
2. `-d <data>` (`--config-data`): a preset name (`default` or `relaxed`) or the YAML text of a configuration.
   `-c` and `-d` cannot be combined.
3. Otherwise the tool searches the current directory, then each parent directory, for `.yamllint`,
   `.yamllint.yaml`, or `.yamllint.yml` (checked in this order in each directory); the nearest file wins.
4. When none is found, the `default` preset applies.

Patterns in `ignore` and `yaml-files` are relative to the folder of the configuration file (the working directory
for `-d`). The configuration file is itself a YAML file: the default `yaml-files` patterns match `.yamllint.yaml`
and `.yamllint.yml`, so a folder search lints it and `yamllint --list-files` lists it; add it to `ignore` to skip it.
A program that uses the library gets the same discovery from `SettingsResolver.ResolveAsync`; see *Using the Library*.

## Presets and Extends

`default` enables the usual rules, with a few as warnings and several off. `relaxed` extends `default` with more
warnings and larger limits. A configuration without `extends` starts with no rule enabled, so begin it with
`extends: default`. `extends` also accepts the path of another configuration file; the rules of your file change
the base option by option. The level of each rule in each preset is listed in *Rules*.

The `default` preset makes `document-start`, `comments`, `comments-indentation`, and `truthy` warnings and leaves
`document-end` off; the `relaxed` preset turns `comments`, `comments-indentation`, `document-start`, and `truthy` off
and allows one space inside braces and brackets.

```yaml
extends: default

# Files to skip: .gitignore patterns, relative to this file
ignore: |
  generated/
  *.min.yaml

# Which files a folder search selects
yaml-files:
  - '*.yaml'
  - '*.yml'
  - .yamllint

rules:
  line-length:
    max: 120
    level: warning
  trailing-spaces: disable
  empty-lines:
    max: 1
    ignore: |
      legacy/
```

## Keys

| Key | Meaning |
| --- | --- |
| `extends` | `default`, `relaxed`, or the path of another configuration file |
| `rules` | Maps a rule name to its setting |
| `ignore` | Files to skip, as lines of `.gitignore` patterns (a block or a list) |
| `ignore-from-file` | The same patterns, read from one or more files; not together with `ignore` |
| `yaml-files` | Patterns of the files to lint in a folder |
| `locale` | Accepted, not used yet |

A rule setting is `enable` (switch the rule on with its default options and level `error`), `disable`, or a mapping
with `level` (`error` or `warning`), `ignore` (patterns for the files the rule skips), and the options of the rule,
which are listed in *Rules*. Any other top-level key is an error.

Every error in a configuration is listed, with its line and column, as `file(line,column): error: message` on the
error output; nothing is linted and the exit code is 1. Typical errors are an unknown rule name (with a
suggestion), an unknown key, a wrong option value, and a bad `level`.

## Directive Comments

A directive is a comment that starts with `#`, a space, and `yamllint`. It accepts one known exception without
changing the configuration.

| Directive | Effect |
| --- | --- |
| `# yamllint disable` | Switch rules off from this line on, until an enable |
| `# yamllint enable` | Switch rules on again from this line on |
| `# yamllint disable-line` | At the end of a line: that line. On its own line: the next line |
| `# yamllint disable-file` | Skip the whole file; it must be the first line |

Add `rule:<id>` words to name rules, for example `# yamllint disable rule:line-length rule:trailing-spaces`;
without them the directive covers all rules. Write directives exactly as shown, with one space after `#` and one
space between the words, as in Python's yamllint; any other spelling is a plain comment. A directive works only in
a real comment, not in a quoted string or a block scalar, and a rule name that does not exist is ignored. The `syntax`
problem is suppressed only by `disable-file`.

```yaml
# yamllint disable rule:line-length
description: <a long line>
# yamllint enable rule:line-length
```

`yamllint help directives` has the details.
