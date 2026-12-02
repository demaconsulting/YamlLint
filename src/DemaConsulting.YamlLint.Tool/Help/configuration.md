---
title: Configuration
summary: Configuration file, keys, gitignore-style ignore, presets, and errors.
aliases:
  - gitignore
  - config
  - configuration-file
  - settings
  - yamllint-yaml
  - presets
  - ignore
tags:
  - reference
order: 3
see-also:
  - rules
  - directives
  - command-line
examples:
  - name: config
    kind: source
    language: yaml
    save-as: project.yaml
    description: A project configuration. Save it as .yamllint.yaml and the tool finds it.
    content: |
      extends: default
      ignore: |
        generated/
      rules:
        line-length:
          max: 90
        empty-lines:
          level: warning
        trailing-spaces: disable
  - name: long
    kind: source
    language: yaml
    save-as: long.yaml
    description: A line of 98 characters, which is over the maximum of 90 that the configuration sets.
    content: |
      ---
      description: This sentence has many separate words, so this line is longer than eighty characters.
  - name: generated
    kind: source
    language: yaml
    save-as: generated/big.yaml
    description: A file in a folder that the ignore list of the configuration skips.
    content: |
      ---
      description: This sentence has many separate words, so this line is longer than eighty characters.
  - name: broken
    kind: source
    language: yaml
    save-as: broken-config.yaml
    description: A configuration with a misspelled rule name.
    content: |
      rules:
        trailing-space: enable
  - name: check
    kind: command
    language: shell
    description: The maximum of the configuration applies. Exits 1.
    content: '{{tool}} -c project.yaml long.yaml'
    exit: 1
    expect: 'line too long (98 > 90 characters)'
  - name: check-ignored
    kind: command
    language: shell
    description: A file that the ignore list matches is not linted, even when named. Exits 0.
    content: '{{tool}} -c project.yaml generated/big.yaml'
    expect: 'No YAML files were found'
  - name: check-broken
    kind: command
    language: shell
    description: A configuration error is printed with its position, and nothing is linted. Exits 1.
    content: '{{tool}} -c broken-config.yaml long.yaml'
    exit: 1
    expect: 'broken-config.yaml(2,3): error: unknown rule "trailing-space"'
  - name: check-data
    kind: command
    language: shell
    description: Give the configuration on the command line instead of a file. Exits 0.
    content: "{{tool}} -d '{extends: default, rules: {line-length: {max: 120}}}' long.yaml"
  - name: list-files
    kind: command
    language: shell
    description: In a folder that has a .yamllint.yaml, the configuration file is listed with the others.
    content: '{{tool}} --list-files'
    expect: '.yamllint.yaml'
---
`yamllint` reads a configuration in the format of the Python tool `yamllint`.
Without any configuration the preset `default` applies. A configuration is a
YAML mapping; an empty file is valid. A configuration without `extends` starts
with no rule enabled, so begin it with `extends: default` unless you want
only the rules that it lists.

**Where it goes.** Save it as `.yamllint`, `.yamllint.yaml`, or
`.yamllint.yml` (checked in this order) in the folder where you run the tool,
or in any parent folder; the nearest one wins. The example `config` is such a
file; save it under that name and the tool finds it. Two options override the
search: `-c <file>` uses that file (the examples use `-c project.yaml`), and
`-d <preset-or-yaml>` takes a preset name (`default`, `relaxed`) or the YAML
text of a configuration, as in `check-data`. Do not give both. Patterns in
`ignore` and `yaml-files` are relative to the folder of the configuration
file (the working directory for `-d`).

**The configuration file is itself a YAML file.** The default `yaml-files`
patterns (`*.yaml`, `*.yml`, `.yamllint`) match `.yamllint.yaml` and
`.yamllint.yml` too, so a folder search lints the configuration file with the
same rules, and `yamllint --list-files` lists it (see `list-files`).
Add it to `ignore` if you want it skipped.

**Keys.** Any other top-level key is an error.

| Key | Meaning |
| --- | --- |
| `extends` | `default`, `relaxed`, or the path of another configuration file. |
| `rules` | Maps a rule name to its setting; see below. |
| `ignore` | Files to skip, as `.gitignore`-style patterns, one per line (a block or a list). |
| `ignore-from-file` | The same patterns read from one or more files; not with `ignore`. |
| `yaml-files` | Patterns of the files to lint in a folder; default `*.yaml`, `*.yml`, `.yamllint`. |
| `locale` | Accepted and not used yet. |

**Presets.** `default` enables the usual rules; a few of them are warnings,
and several are off. `relaxed` extends `default` with more warnings and larger
limits. The card [[rules]] lists the rules and their levels in each preset. Under
`extends`, your `rules` change the base option by option; `disable` replaces
the setting, and your `ignore` or `yaml-files` replaces the base value.

**A rule setting** is one of:

- `enable`: switch the rule on with its default options and level `error`.
- `disable`: switch the rule off.
- a mapping with `level` (`error` or `warning`), `ignore` (patterns for the
  files the rule skips), and the options of the rule, for example
  `line-length: {max: 100}` or the block form shown in `config`.

A warning problem exits 0, unless you run with `--strict` (exit 2). Use
`yamllint help <rule>` to see the options and defaults of a rule.

**Option values are checked.** An option name is case-sensitive, and an unknown
name is an error. A whole number must be unquoted and in range (for example
`max: 0` or more), a boolean is `true` or `false` (unquoted), and a choice such as
`type: unix` must be one of the listed words. The card of each rule has a
"Valid values" paragraph, or says that the rule has no options.

**Quote the words YAML 1.1 reads as booleans.** As in the Python tool, `on`,
`off`, `yes`, `no`, `true`, and `false` are booleans, so where a setting needs
text (a list option such as `allowed-values`, an `ignore` or `yaml-files`
pattern) an unquoted one is an error with its position and the quoted
spelling: write `allowed-values: ['on', 'off']`, not `[on, off]`. A boolean
option accepts `yes` and `on` as well as `true`.

All 23 rules are checked; [[rules]] lists them.

**Fixing.** `yamllint --fix` uses the configuration in the same way: it fixes
only the rules that are enabled, honors the options of each rule and the
`ignore` patterns, and fixes the configuration file too, unless you ignore it.
See [[fixing]].

**Errors.** Every problem of a configuration is listed as
`file(line,column): error: message`, with a 1-based position, on the error
output, and nothing is linted (exit 1; see `check-broken`). Typical messages:
an unknown rule name (with a "did you mean" hint), an unknown key, a wrong
type or range for an option of a checked rule, a bad `level`, and invalid
YAML in the configuration. Fix them all, then run again.

**In code.** The NuGet library `DemaConsulting.YamlLint` resolves the
configuration the same way: `SettingsResolver.ResolveAsync` applies the order
of this card (a file, then data, then the nearest file, then `default`) and
`YamlLinter.LintFilesAsync` lints with the settings.
