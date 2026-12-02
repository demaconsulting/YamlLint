# Introduction

The diagram below shows how YamlLint is used: prepare the YAML files and an optional `.yamllint.yaml`, run
`yamllint` locally, in CI, or from an AI agent, read the problems in one of four formats together with the exit code,
and use them to fix the files, gate a pipeline, or annotate a GitHub pull request.

![YamlLint workflow: prepare YAML files and an optional .yamllint.yaml, run yamllint, get problems in standard,
parsable, github, or json format with an exit code, then fix the files, gate CI, show GitHub annotations, or let AI
agents read the rule help](workflow.svg)

## Purpose

YamlLint is a YAML linter and fixer for .NET, delivered as the `DemaConsulting.YamlLint` .NET library and the
`DemaConsulting.YamlLint.Tool` .NET tool (command `yamllint`), which is a thin command-line front-end over the
library. It is a .NET equivalent of Python's yamllint and yamlfix, reading yamllint-compatible `.yamllint.yaml`
configuration, so a project can lint and fix its YAML without installing Python.

This version lints with all 23 of yamllint's rules (the line rules and the rules for document markers, spacing,
indentation, flow collections, comments, anchors, keys, and the values of scalars) and reports YAML that cannot be
parsed. `yamllint --fix` fixes the problems of all the rules, some of them partly. A fix never changes what the YAML
loads to, with one deliberate exception: `key-ordering` reorders the keys of a mapping. A fix that would change the
loaded data is refused and reported with its reason, while the other fixes are still applied; the problems that remain
are reported. YAML that cannot be parsed is never changed: its `syntax` problem is reported and the file is left as it
is.

## Scope

This user guide covers:

- Installation instructions
- Linting files and folders, and reading the report
- Fixing files with `--fix`, and previewing the changes with `--dry-run`
- Configuration: discovery, presets, `extends`, `ignore`, and `yaml-files`
- The rules, their options, and which of them `--fix` fixes
- Directive comments that suppress problems
- Output formats and exit codes, including use in CI
- Using the library, and using the tool from AI agents
- The built-in `yamllint help` command
- Command-line options reference
- Self-validation

# Continuous Compliance

YamlLint follows the
[Continuous Compliance](https://github.com/demaconsulting/ContinuousCompliance) methodology, which ensures
compliance evidence is generated automatically on every CI run.

## Key Practices

- **Requirements Traceability**: Every requirement is linked to passing tests, and a trace matrix is
  auto-generated on each release
- **Linting Enforcement**: LintMark, TextLint, and yamllint are enforced before any build proceeds
- **Automated Audit Documentation**: Each release ships with generated requirements, justifications,
  trace matrix, and quality reports
- **CodeQL and SonarCloud**: Security and quality analysis runs on every build

# Installation

The command-line tool is the NuGet package **`DemaConsulting.YamlLint.Tool`** (the command is `yamllint`). Install it
in a local tool manifest, which is the recommended way for a repository, and run it with `dotnet yamllint`:

```bash
dotnet new tool-manifest
dotnet tool install DemaConsulting.YamlLint.Tool
dotnet yamllint --version
```

For CI or for one machine, install it globally and run it as `yamllint`:

```bash
dotnet tool install --global DemaConsulting.YamlLint.Tool
yamllint --version
```

> **Do not install the wrong package.** `DemaConsulting.YamlLint` (without `.Tool`) is the library, which cannot be
> installed as a tool, and `pip install yamllint` installs Python's yamllint, a different program with the same command
> name. If both Python's tool and this tool are installed globally, the one earlier on `PATH` runs, so prefer the local
> tool manifest and `dotnet yamllint`, or install this tool with `--tool-path <dir>` and run it by full path.

The reusable library is published separately as the `DemaConsulting.YamlLint` NuGet package, for applications
that want to embed YamlLint rather than run the command-line tool; see the *Using the Library* section.

```bash
dotnet add package DemaConsulting.YamlLint
```

# Usage

## Display Version

Display the tool version:

```bash
yamllint --version
```

## Linting Files

When invoked with no arguments, the tool lints the YAML files of the current directory and its sub-folders and
prints only the problems it finds, without a banner. A clean run prints nothing:

```bash
yamllint
```

Pass files or folders to lint them instead. A folder is searched for the files that match `yaml-files`
(`*.yaml`, `*.yml`, and `.yamllint` unless the configuration says otherwise); a file that is named explicitly is
always linted unless an `ignore` pattern matches it. A folder that is named explicitly is searched even when it is a
symbolic link, but a symbolic link to a folder that is found during the search is not followed. Use `--` before paths
that start with a dash:

```bash
yamllint src/ config.yaml
yamllint --list-files .
```

`--list-files` prints the files that would be linted and exits, which is useful to check `ignore` and
`yaml-files`.

A problem report in the default `standard` format looks like this:

```text
bad.yaml
  2:11  error    trailing spaces  (trailing-spaces)
  3:81  error    line too long (98 > 80 characters)  (line-length)

2 problems: 2 errors, 0 warnings in 1 file
Rule help: yamllint help line-length, yamllint help trailing-spaces
All help topics: yamllint help
```

Each problem has a line, a 1-based column, a level (`error` or `warning`), a message that uses the wording of
yamllint, and the rule that found it. YAML that cannot be parsed is reported as a `syntax` problem, and the
rules still check the text before the error (the line rules check every line).

## Fixing Files

`--fix` fixes the problems that have a fix and reports the others. It changes only the files that need a change:

```bash
yamllint --fix .
yamllint --fix --dry-run .
```

A fix run loops: it lints the text, applies the fixes of all fixable problems that do not overlap in one step, and
lints again, until no fixable problem is left, a pass makes no progress, or 10 passes are made. After every pass it
compares the data that the text loads to with the data before. The comparison follows YAML 1.1 as yamllint's loader
does: `yes` and `true` are the same value, `010` is the number 8, and a plain `8` is not the quoted string `"8"`;
comments, spacing, quoting style, and the names of anchors do not matter. A pass that would change the data is not
applied: the fixes that would change it are refused, the others are applied, and each refused fix is printed as a
note such as `a.yaml:3:5: not fixed (colons): the fix would change the data that the file loads to`. A file that
does not parse is never changed and reports its `syntax` problem.

A file keeps its encoding, its byte order mark, and its line ending style, except where the `new-lines` rule asks
for the other style; it is written through a temporary file in its folder, and only when its text changed. The rules
decide what is fixed: a rule that is disabled, a file that a rule ignores, and a line that a `# yamllint` directive
switches off are not changed.

The report of a fix run lists, for each changed file, how many problems were fixed and by which rules, then the
total, and then the problems that remain, in the selected format, with the exit codes of a lint run for those
problems:

```text
bad.yaml: fixed 2 problems (line-length 1, trailing-spaces 1)
Fixed 2 problems in 1 file.
```

`--dry-run` shows what would change as a unified diff and writes nothing; it exits with code 1 when any file would
change, so that it can gate a pipeline. With `--format json` every problem has a `fixable` field, and a fix run adds
a `fix` object with the counts, the files that changed or had a refused fix, and the diff of a dry run.

These rules have a fix (the help card of each rule says exactly what is left):

| Rule | Fixable | What the fix does |
| --- | --- | --- |
| `trailing-spaces` | yes | Removes the trailing whitespace; a block scalar is rewritten with the same value |
| `new-line-at-end-of-file` | yes | Adds the line break that the file already uses |
| `new-lines` | yes | Gives every line the expected terminator |
| `empty-lines` | yes | Removes surplus blank lines; a multi-line scalar is rewritten with the same value |
| `document-start`, `document-end` | partial | Adds or removes the marker; a marker that separates two documents stays |
| `colons`, `commas`, `hyphens` | yes | Sets the gaps to the allowed spaces; nested blocks and commas move along |
| `braces`, `brackets` | partial | Sets the spaces inside; a forbidden collection is not rewritten |
| `comments` | yes | Adds the space after `#` and the spaces in front of a comment |
| `comments-indentation` | yes | Indents the comment like the content after it, or before it when that is nearer |
| `line-length` | partial | See below |
| `truthy` | yes | Writes `true` or `false` for `yes`, `On`, `off`, and the like (the first allowed word) |
| `octal-values` | partial | Writes `010` as `8` and `0o10` as `'0o10'`; `%YAML 1.2` documents stay |
| `float-values` | partial | Writes `.5` as `0.5` and `1.0e-3` as `0.001`; `.nan` and `.inf` stay |
| `empty-values` | partial | Writes `null` after the colon or hyphen; the key of `{key:}` stays |
| `key-duplicates` | partial | Keeps the last entry of a repeated key and removes earlier ones; merge keys stay |
| `key-ordering` | partial | Sorts the entries of a mapping with their comments; only the key order changes |
| `quoted-strings` | partial | Adds, changes, or removes quotes and keeps the value; some values stay |
| `anchors` | partial | Renames a repeated anchor and its aliases, removes an unused one; undeclared aliases stay |

For `line-length` only the lines over the limit change. A comment on a line of its own is re-wrapped (its indentation
and number signs stay, a bare `#` ends a paragraph, a URL is never broken, and directives are left alone). A plain,
single-quoted, or double-quoted scalar and a folded block scalar are wrapped at single spaces, which keeps the value,
and a value that does not fit behind its key moves to the next line. A flow collection is split after its commas. A
comment behind content moves to a line of its own above it. When none of these makes the lines fit (a word longer than
the limit, when the rule does not accept long words, or a literal block scalar), the value is rewritten as a
double-quoted scalar with escaped line continuations. A key that is too long becomes an explicit key with a
double-quoted scalar, the header of a block scalar that does not fit behind its key moves to the line below it, and a
list item in a comment that is one long URL puts the URL on a line of its own. An alias, an anchor, a tag, and a number
that is too long stay.

What stays after `--fix` is limited to YAML that does not parse, and to a few rare forms where the only fix would change
what a loader reads: a document marker `---` that would add a document to a file of only `...` markers, a space before a
colon after a tag with no key (`!!null : a`), the empty key of `{ : }`, the odd indentation of tabs or of the explicit
key forms `? a` and `: b` that follow each other, `.nan` and `.inf` that `float-values` forbids, a double-quoted string
with an escape that single quotes cannot hold, and an alias that is not declared.

Fixing is the same engine for the library: `YamlFixer.FixText` and `YamlFixer.FixFilesAsync` in the
`DemaConsulting.YamlLint.Fixing` namespace give a `FixedFile` or a `FixResult` with the applied and refused fixes and
the remaining problems. The topic `yamllint help fixing` explains the details.

## Display Help

Display usage information:

```bash
yamllint --help
```

The usage information ends with a pointer to the built-in help.

## Built-in Help

The `help` command prints help topics that explain each task with worked examples, for people and
for AI agents that have only the installed tool. List the topics, then print one with its examples:

```bash
yamllint help
yamllint help getting-started
yamllint help line-length
```

There are 32 topics: `getting-started`, `command-line`, `configuration`, `directives`, `output-formats`, `rules`,
`syntax`, `fixing`, `self-validation`, and one for each rule (`line-length`, `trailing-spaces`,
`new-line-at-end-of-file`, `new-lines`, `empty-lines`, `document-start`, `document-end`, `colons`, `commas`, `hyphens`,
`braces`, `brackets`, `comments`, `comments-indentation`, `indentation`, `truthy`, `octal-values`, `float-values`,
`empty-values`, `anchors`, `key-duplicates`, `key-ordering`, and `quoted-strings`). Every rule that appears in a report
has a topic with the rule's name: it says what the rule checks, lists its options with their defaults, shows a failing
and a corrected example, and explains how to fix the problem. The `rules` topic lists all 23 yamllint rules and
whether `--fix` fixes them, and `syntax` explains the problem that is reported for YAML that cannot be parsed. `--tag
rule` lists the rule topics.

Add `--search <words>` to find a topic, `--example <name>` to print one example of a topic, and
`--json` to get any help answer as JSON. `help` is a command, not an option: it must be the first
argument, and `--silent` and `--log` do not apply to it. It exits with code 0 on success, and with
code 2 after printing a hint for an unknown topic or a wrong help argument.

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
A program that uses the library gets the same discovery from `SettingsResolver.ResolveAsync`; see the
*Using the Library* section.

## Presets and Extends

`default` enables the usual rules, with a few as warnings and several off. `relaxed` extends `default` with more
warnings and larger limits. A configuration without `extends` starts with no rule enabled, so begin it with
`extends: default`. `extends` also accepts the path of another configuration file; the rules of your file change
the base option by option.

This table gives the level of each rule in each preset (a rule that is off reports nothing).

| Rule | `default` | `relaxed` |
| :--- | :--- | :--- |
| `anchors` | error | error |
| `braces` | error | warning (`max-spaces-inside: 1`) |
| `brackets` | error | warning (`max-spaces-inside: 1`) |
| `colons` | error | warning |
| `commas` | error | warning |
| `comments` | warning | off |
| `comments-indentation` | warning | off |
| `document-end` | off | off |
| `document-start` | warning | off |
| `empty-lines` | error | warning |
| `empty-values` | off | off |
| `float-values` | off | off |
| `hyphens` | error | warning |
| `indentation` | error | warning (`indent-sequences: consistent`) |
| `key-duplicates` | error | error |
| `key-ordering` | off | off |
| `line-length` | error | warning (`allow-non-breakable-inline-mappings: true`) |
| `new-line-at-end-of-file` | error | error |
| `new-lines` | error | error |
| `octal-values` | off | off |
| `quoted-strings` | off | off |
| `trailing-spaces` | error | error |
| `truthy` | warning | off |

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
with `level` (`error` or `warning`), `ignore` (patterns for the files the rule skips), and the options of the rule.
Any other top-level key is an error.

Every error in a configuration is listed, with its line and column, as `file(line,column): error: message` on the
error output; nothing is linted and the exit code is 1. Typical errors are an unknown rule name (with a
suggestion), an unknown key, a wrong option value, and a bad `level`.

# Rules

Every rule has a name, a level, and optionally options. `yamllint help <rule>` explains a rule that is checked.

## The Rules

| Rule | Checks | Level in `default` |
| --- | --- | --- |
| `line-length` | Lines longer than `max` (default 80) characters; see the options below | error |
| `trailing-spaces` | Spaces or tabs at the end of a line | error |
| `new-line-at-end-of-file` | A missing line break at the end of the file | error |
| `new-lines` | A line break style other than `type` (`unix`, `dos`, or `platform`; default `unix`) | error |
| `empty-lines` | More than `max` (default 2) blank lines in a row; `max-start` and `max-end` at the edges | error |
| `document-start` | A document that does not start with `---`, or, with `present: false`, one that does | warning |
| `document-end` | A document that does not end with `...`, or, with `present: false`, one that does | disabled |
| `colons` | Spaces before a colon (more than 0) or after it (more than 1), and after a question mark | error |
| `commas` | Spaces before a comma (more than 0), or after it (fewer than 1 or more than 1) | error |
| `hyphens` | More than 1 space after the hyphen of a list entry | error |
| `indentation` | A line not indented like its level (by `spaces`, default `consistent`) | error |
| `braces` | A flow mapping `{...}` that is forbidden, or has spaces inside the braces | error |
| `brackets` | A flow sequence `[...]` that is forbidden, or has spaces inside the brackets | error |
| `comments` | A comment with no space after `#`, or fewer than 2 spaces after content | warning |
| `comments-indentation` | A comment on its own line not indented like the content around it | warning |
| `truthy` | A plain `yes`, `no`, `on`, `off`, or spelling of `true` or `false` that is not allowed | warning |
| `octal-values` | A plain number such as `010` or `0o10` that a loader may read as octal | disabled |
| `float-values` | A float such as `.5`, `10e-6`, `.nan`, or `.inf` that an option forbids | disabled |
| `empty-values` | A mapping value or a hyphen with no content, which loads as null | disabled |
| `anchors` | An alias of an undeclared anchor; with options, a repeated or an unused anchor | error |
| `key-duplicates` | A key that a mapping has more than once; with an option, a repeated merge key `<<` | error |
| `key-ordering` | A key that sorts before the key before it, by Unicode code point | disabled |
| `quoted-strings` | A string that is not quoted, is quoted with the wrong quotes, or is redundantly quoted | disabled |

The options of `line-length` are `max`, `allow-non-breakable-words` (default `true`), and
`allow-non-breakable-inline-mappings` (default `false`). The other options are:

- `document-start`, `document-end`: `present` (`true`; `false` forbids the marker).
- `colons`: `max-spaces-before` (0) and `max-spaces-after` (1).
- `commas`: `max-spaces-before` (0), `min-spaces-after` (1), and `max-spaces-after` (1).
- `hyphens`: `max-spaces-after` (1).
- `indentation`: `spaces` (`consistent`; or a whole number from 1), `indent-sequences` (`true`; `false`, `whatever`, or
  `consistent`), and `check-multi-line-strings` (`false`).
- `braces` and `brackets`: `forbid` (`false`; `true` or `non-empty`), `min-spaces-inside` (0),
  `max-spaces-inside` (0), `min-spaces-inside-empty` (-1), and `max-spaces-inside-empty` (-1).
- `comments`: `require-starting-space` (`true`), `ignore-shebangs` (`true`), and `min-spaces-from-content` (2).
- `comments-indentation`: no options.
- `truthy`: `allowed-values` (`['true', 'false']`; a list of the 18 words `yes`, `Yes`, `YES`, `no`, `No`, `NO`,
  `true`, `True`, `TRUE`, `false`, `False`, `FALSE`, `on`, `On`, `ON`, `off`, `Off`, `OFF`) and `check-keys` (`true`).
- `octal-values`: `forbid-implicit-octal` (`true`) and `forbid-explicit-octal` (`true`).
- `float-values`: `require-numeral-before-decimal`, `forbid-scientific-notation`, `forbid-nan`, and `forbid-inf` (all
  `false`).
- `empty-values`: `forbid-in-block-mappings`, `forbid-in-flow-mappings`, and `forbid-in-block-sequences` (all `true`).
- `anchors`: `forbid-undeclared-aliases` (`true`), `forbid-duplicated-anchors` (`false`), and
  `forbid-unused-anchors` (`false`).
- `key-duplicates`: `forbid-duplicated-merge-keys` (`false`).
- `key-ordering`: `ignored-keys` (an empty list of regular expressions; a key that one of them matches anywhere is left
  out of the check).
- `quoted-strings`: `quote-type` (`any`; `single`, `double`, or `consistent`), `required` (`true`; `false` or
  `only-when-needed`), `extra-required` and `extra-allowed` (empty lists of regular expressions; `extra-required`
  is not allowed with `required: true`, and `extra-allowed` only with `only-when-needed`), `allow-quoted-quotes`
  (`false`), and `check-keys` (`false`). A string needs quotes when it would load as another type (`"true"`, `"8080"`,
  `"2001-01-01"`, `""`) or would not read back as the same plain text.

Every option that counts spaces is an unquoted whole number from -1 up, and -1 switches that check off. For the
empty-collection options of `braces` and `brackets`, -1 means that the option for a collection that is not empty
applies. The `forbid` option takes `true`, `false`, or the word `non-empty`; `present`, `require-starting-space`,
`ignore-shebangs`, the options of `anchors` and `key-duplicates`, `allow-quoted-quotes`, and `check-keys` take
`true` or `false`. A value below -1, a fraction, a quoted number, or a word where a number is
expected is a configuration error that names the option. `spaces` of `indentation` is a whole number from 1 or the word
`consistent`, and `indent-sequences` takes `true`, `false`, `whatever`, or `consistent`. The `default` preset makes
`document-start`, `comments`, and `comments-indentation` warnings and leaves `document-end` off; the `relaxed` preset
turns `comments`, `comments-indentation`, and `document-start` off and allows one space inside braces and brackets.

The always-on `syntax` problem reports YAML that cannot be parsed. Its column is approximate for some errors, and
only `# yamllint disable-file` suppresses it.

## Rules and Fixes

All 23 rules of yamllint are checked, and each is listed in the table above with the preset levels in the section
*Presets and Extends*. `yamllint --fix` fixes the problems of all rules, some partly (see *Fixing Files*): `truthy`
words, octal and float numbers, empty values, repeated keys, key order, quotes, anchors, and indentation are rewritten
with the value kept, except that `key-ordering` changes the order of keys. `yamllint help rules` shows which rules the
installed version fixes.

## Known Differences from yamllint

The rules report the message and position of Python's yamllint 1.38. The differences that are known are these:

- A file that does not parse is checked up to the error, and a few findings near the error can differ: yamllint holds
  back the last tokens before an error, and the YAML parser of this tool is stricter in some places (for example a
  comment that follows a plain scalar and is followed by more text) and reports its error earlier.
- The YAML parser accepts a bare document after `...` and a tab after a value (`a:<tab>1`), where yamllint reports a
  syntax error; the rules check such files.
- A single line without a final line break gets line 1 from `document-end`, where yamllint reports line 0.
- A comment on the last line of a file that has no final line break is checked, where yamllint can miss it.
- A carriage return that is not followed by a line feed, at the end of a file, is not a line break for the line rules,
  and the YAML parser reads it as one.
- A value below -1 for an option that counts spaces is a configuration error; yamllint accepts it and then reports
  every line. The same holds for a `spaces` of `indentation` below 1.
- With `check-multi-line-strings`, a blank line with a carriage return inside a multi-line scalar is not a continuation
  line for `indentation`, where yamllint reports it as not indented in a file with carriage return line feed endings.
- An unquoted list for `truthy: allowed-values` (`[true, false]`) is accepted, where yamllint reads booleans and
  rejects the configuration.
- The scanner of the YAML parser reads `{key:}` and `[key:]` as a plain key that ends with a colon; the rules for
  truthy, octal, and float values check the key without the colon, and `empty-values` treats `{key:}` as an empty value,
  as yamllint does.
- `key-ordering` compares keys by Unicode code point, as yamllint documents. Python on Windows compares characters
  outside the Basic Multilingual Plane by their UTF-16 units, so it can order such keys differently. The `locale`
  option of yamllint, which sorts by locale, is not supported.
- The patterns of `ignored-keys`, `extra-required`, and `extra-allowed` are .NET regular expressions, searched anywhere
  in the text. They agree with Python's for common patterns, but a pattern with Python-only syntax, such as
  `(?P<name>...)`, is a configuration error. A pattern that cannot finish in two seconds does not match.
- `quoted-strings` decides that a string needs quotes with the scanner of this tool, so a string with an unusual
  character, such as a raw U+0085, can be decided differently. `anchors` accepts more characters in an anchor name than
  yamllint, and the rules after a character that only one of the scanners rejects are checked differently.
- `required: only-when-needed` treats a string that holds a tab as needing quotes, as yamllint does; `0o7` is a number.
- `required: only-when-needed` does not report the quotes of a string in a flow collection that has a question mark,
  starts or ends with a colon, or (for a key) has a colon: yamllint reports them, but a loader reads the text without
  quotes as something else, so no fix could settle the report.

# Directives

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
a real comment, not in a quoted string or a
block scalar, and a rule name that does not exist is ignored. The `syntax` problem is suppressed only by
`disable-file`.

```yaml
# yamllint disable rule:line-length
description: <a long line>
# yamllint enable rule:line-length
```

`yamllint help directives` has the details.

# Output Formats and Exit Codes

Select the report format with `-f` (`--format`):

| Format | Output |
| --- | --- |
| `standard` | Problems grouped by file with a summary and pointers to the rule help (default) |
| `parsable` | One line per problem: `file:line:column: [level] message (rule)` |
| `github` | One workflow annotation per problem: `::error file=...,line=...,col=...,title=<rule>::message` |
| `json` | One JSON document, see below |

The `json` document has a `summary` (`filesChecked`, `errors`, `warnings`, `failures`, `exitCode`, `strict`), the
`problems` (`file`, `line`, `column`, `level`, `rule`, `message`, and `helpCommand`, the command that explains the
rule), the `failures` (configuration and file errors), and `help` pointers (`index` and `rules`).

`--no-warnings` leaves the warnings out of the report and of the counts. `--silent` suppresses the console output
but keeps the exit code, and `--log <file>` writes the output to a file as well.

| Exit code | Meaning |
| --- | --- |
| 0 | No error-level problem; warnings do not fail the run unless `--strict` is given |
| 1 | Error-level problems, a configuration error, a file that could not be read, or a wrong command line |
| 2 | Only warnings were found and `--strict` is set (`yamllint help` also uses 2 for an unknown topic) |

## Using YamlLint in CI

A pipeline step only needs the tool and the exit code. In GitHub Actions the `github` format turns each problem
into an annotation on the changed file:

```yaml
- name: Lint YAML
  run: |
    dotnet tool install --global DemaConsulting.YamlLint.Tool
    yamllint --format github --strict .
```

# Using the Library

The `DemaConsulting.YamlLint` package performs the same linting without the command line. `YamlLinter` is the entry
point. `SettingsResolver` finds and loads the configuration that applies to a directory exactly as the tool does, and
gives the `SettingsRoot` that the ignore patterns are relative to. Configuration errors and unreadable files are
returned in the results rather than thrown:

```csharp
using DemaConsulting.YamlLint.Configuration;
using DemaConsulting.YamlLint.Linting;

var workingDirectory = Directory.GetCurrentDirectory();
var resolved = await SettingsResolver.ResolveAsync(workingDirectory, cancellationToken: cancellationToken);
if (!resolved.Succeeded)
{
    foreach (var diagnostic in resolved.Diagnostics)
    {
        Console.Error.WriteLine(diagnostic);
    }

    return 1;
}

var result = await YamlLinter.LintFilesAsync(
    new LintFilesRequest
    {
        Settings = resolved.Settings!,
        Paths = ["src"],
        WorkingDirectory = workingDirectory,
        SettingsRoot = resolved.SettingsRoot
    },
    cancellationToken);

foreach (var problem in result.Problems)
{
    Console.WriteLine($"{problem.FilePath}:{problem.Line}:{problem.Column}: {problem.RuleId}: {problem.Message}");
}

foreach (var failure in result.Failures)
{
    Console.Error.WriteLine($"{failure.Path}: {failure.Message}");
}

return result.ErrorCount > 0 || result.Failures.Count > 0 ? 1 : 0;
```

`SettingsResolver.ResolveAsync(workingDirectory, configFile, configData, cancellationToken)` uses the explicit
`configFile` if one is given, else the explicit `configData` (a preset name or YAML text), else the nearest
`.yamllint`, `.yamllint.yaml`, or `.yamllint.yml` of the working directory or its parents, else the `default` preset.
Its result has `Settings`, `Diagnostics`, `SettingsRoot`, and `ConfigFile`. Other entry points are
`SettingsLoader.LoadFileAsync`, `SettingsLoader.Parse`, and `SettingsLoader.ParseConfigData` (configuration from a
file or from text), `SettingsLocator.Find` (the search alone), `YamlLintSettings.Default` and
`YamlLintSettings.Relaxed` (the presets), and `YamlLinter.LintText` (lint a string). `LintResult` carries the
problems, the file failures (`FileFailure`, in the `DemaConsulting.YamlLint.FileSelection` namespace), the number of
files checked, and the error and warning counts. The path of a configuration problem (`SettingsDiagnostic.FilePath`)
is the path as it was passed in, and the full path for a file that the search found.

Settings, results, and problems are immutable and the linter keeps no state, so one settings instance can be
shared by many threads at once. `LintFilesAsync` honors its `CancellationToken` by throwing
`OperationCanceledException` (it may be a `TaskCanceledException`); a token that is already canceled cancels the run
before any file is checked. Files are linted in a deterministic order: the paths in the order given, and the files
below a folder in ordinal order of their relative path. The options of each rule and their valid ranges are listed in
the `DemaConsulting.YamlLint.Rules` API page and in the help card of the rule (`yamllint help line-length`).

## API Reference

The API reference ships **inside the `DemaConsulting.YamlLint` NuGet package**, in the package's `api/` folder, as
Markdown generated from the XML doc comments by ApiMark and organized for gradual disclosure, so a developer or a
coding agent can read one small page at a time. Start at `api/api.md` (the index, one row per namespace), open a
namespace page for an overview, the common usage steps, and a complete example, then follow the links to type and
member pages. For example, `DemaConsulting.YamlLint.Linting` shows the whole path from configuration discovery to an
exit code, and `DemaConsulting.YamlLint.Configuration` shows how to resolve, load, and change settings. To read it from
a restored package, open the package folder in the NuGet global-packages cache (for example
`~/.nuget/packages/demaconsulting.yamllint/<version>/api/api.md`), or unzip the `.nupkg`. When building from source,
the same files are written to `src/DemaConsulting.YamlLint/api/` (not checked in), and the XML documentation file that
IntelliSense uses ships next to the assembly.

# Using YamlLint with AI Agents

An agent that has only the installed tool can learn it from the tool itself. `yamllint help` lists the topics,
`yamllint help <topic>` prints one with runnable examples, `yamllint help --search <words>` finds a topic, and
`--json` prints any help answer as JSON. Run the linter with `--format json`: every problem names its rule and
carries a `helpCommand` such as `yamllint help line-length`, which explains the rule and how to fix the file, and
the `summary.exitCode` field repeats the exit code of the process.

# Tool Operation

## Self-Validation

Self-validation produces a report demonstrating that YamlLint is functioning
correctly. This is useful in regulated industries where tool validation evidence is required.

### Running Validation

To perform self-validation:

```bash
yamllint --validate
```

To save validation results to a file:

```bash
yamllint --validate --results results.trx
```

The `--result` option is an accepted alias for `--results`.

The results file format is determined by the file extension: `.trx` for TRX (MSTest) format,
or `.xml` for JUnit format.

### Heading Depth

Use `--depth <#>` to control the heading level of the validation output (default: `1`).
This is useful when embedding the validation report into a larger markdown document:

```bash
# Embed validation at heading level 2
yamllint --validate --depth 2
```

### Validation Report

The validation report contains the tool version, machine name, operating system version,
.NET runtime version, timestamp, and test results.

Example validation report:

```text
# DEMA Consulting YamlLint Tool

| Information         | Value                                              |
| :------------------ | :------------------------------------------------- |
| Tool Version        | 1.0.0                                              |
| Machine Name        | BUILD-SERVER                                       |
| OS Version          | Ubuntu 22.04.3 LTS                                 |
| DotNet Runtime      | .NET 10.0.0                                        |
| Time Stamp          | 2024-01-15 10:30:00 UTC                            |

✓ YamlLintTool_VersionDisplay - Passed
✓ YamlLintTool_HelpDisplay - Passed
✓ YamlLintTool_LintDetectsProblems - Passed
✓ YamlLintTool_LintAcceptsCleanFile - Passed
✓ YamlLintTool_LintHonorsConfiguration - Passed
✓ YamlLintTool_FixRepairsProblems - Passed

Total Tests: 6
Passed: 6
Failed: 0
```

### Validation Tests

Each test proves specific functionality works correctly:

- **`YamlLintTool_VersionDisplay`** - `--version` outputs a valid version string.
- **`YamlLintTool_HelpDisplay`** - `--help` outputs usage and options information.
- **`YamlLintTool_LintDetectsProblems`** - linting a file with trailing spaces and a line over 80 characters
  reports both problems and exits with code 1.
- **`YamlLintTool_LintAcceptsCleanFile`** - linting a clean file reports nothing and exits with code 0.
- **`YamlLintTool_LintHonorsConfiguration`** - a configuration file that makes `line-length` a warning and
  disables `trailing-spaces`, with `--strict`, reports only the warning and exits with code 2.
- **`YamlLintTool_FixRepairsProblems`** - `--fix` removes the trailing spaces from a file and wraps its long line,
  exits with code 0, and the fixed file lints clean.

## Silent Mode

Suppress console output:

```bash
yamllint --silent
```

## Logging

Write output to a log file:

```bash
yamllint --log output.log
```

## Error Handling

Unrecognized arguments cause the tool to print an error message to standard error and exit
with a non-zero exit code. For example:

```text
Error: Unsupported argument '--unknown'
```

This behavior enables automated scripts and CI/CD pipelines to detect and surface
misconfiguration failures automatically. Argument errors are found before `--silent` and `--log`
take effect, so they are always printed and never logged.

# Command-Line Options

The following command-line options are supported:

| Option | Description |
| --- | --- |
| `[paths...]` | Files and folders to lint (default: the current directory) |
| `-c`, `--config <file>` | Use this configuration file |
| `-d`, `--config-data <data>` | Use a preset (`default`, `relaxed`) or YAML configuration text; not with `-c` |
| `-f`, `--format <format>` | Report format: `standard`, `parsable`, `github`, or `json` (default: `standard`) |
| `-s`, `--strict` | Exit with code 2 when only warnings are found |
| `--no-warnings` | Do not report warnings |
| `--list-files` | List the files that would be linted, and exit |
| `--fix` | Fix the problems that have a fix, and report the others; the exit code follows the remaining problems |
| `--dry-run` | With `--fix`: show the changes as a unified diff and write nothing; exit 1 when any file would change |
| `-v`, `--version` | Display version information |
| `-?`, `-h`, `--help` | Display help message |
| `--silent` | Suppress console output |
| `--validate` | Run self-validation |
| `--results <file>`, `--result <file>` | Write validation results to file (TRX or JUnit format) |
| `--depth <#>` | Set heading depth for markdown output (default: 1) |
| `--log <file>` | Write output to log file |
| `--` | End of options; the arguments that follow are paths |

# Examples

## Example 1: Lint the Current Directory

```bash
yamllint
```

## Example 2: Lint with a Preset and Machine-Readable Output

```bash
yamllint -d relaxed -f json src/ > yamllint.json
```

## Example 3: Fail a Pipeline on Warnings Too

```bash
yamllint --strict -c ci/yamllint.yaml .
```

## Example 4: Self-Validation with Results

```bash
yamllint --validate --results validation-results.trx
```

## Example 5: Silent Mode with Logging

```bash
yamllint --silent --log tool-output.log
```

## Example 6: Fix the Files, or Check in CI That Nothing Needs Fixing

```bash
yamllint --fix .
yamllint --fix --dry-run --no-warnings .
```

## References

N/A
