---
title: Command-line options
summary: Every option of the tool, its exit codes, and the order of handling.
aliases:
  - options
  - flags
  - usage
tags:
  - reference
order: 2
see-also:
  - configuration
  - output-formats
  - fixing
  - self-validation
examples:
  - name: usage
    kind: command
    language: shell
    description: Print the short usage text. It ends with a pointer to this help.
    content: '{{tool}} --help'
    expect: "Run '{{tool}} help' for topics and examples."
  - name: silent-log
    kind: command
    language: shell
    description: Hide the console output and keep it in a log file.
    content: '{{tool}} --silent --log output.log --version'
  - name: unknown-option
    kind: command
    language: shell
    description: An unknown argument is an error, printed even with --silent. Exits 1.
    content: '{{tool}} --silent --unknown'
    exit: 1
    expect: "Error: Unsupported argument '--unknown'"
  - name: app
    kind: source
    language: yaml
    save-as: src/app.yaml
    description: A file in a folder, with one line of 98 characters.
    content: |
      ---
      description: This sentence has many separate words, so this line is longer than eighty characters.
  - name: lint-directory
    kind: command
    language: shell
    description: Lint a folder, and every YAML file below it. Exits 1 because of the long line.
    content: '{{tool}} src'
    exit: 1
    expect: 'src/app.yaml'
  - name: config-data
    kind: command
    language: shell
    description: Use the preset relaxed. The long line is now a warning, so this exits 0.
    content: '{{tool}} -d relaxed src'
    expect: 'warning'
  - name: strict
    kind: command
    language: shell
    description: With --strict, warnings alone give exit code 2.
    content: '{{tool}} -d relaxed --strict src'
    exit: 2
    expect: 'warning'
  - name: no-warnings
    kind: command
    language: shell
    description: Hide warnings; they no longer count for --strict. Exits 0.
    content: '{{tool}} -d relaxed --strict --no-warnings src'
  - name: list-files
    kind: command
    language: shell
    description: Show which files would be linted, without linting them.
    content: '{{tool}} --list-files src'
    expect: 'src/app.yaml'
---
Usage: `{{tool}} [OPTIONS] [PATH...]`. Each PATH is a file or a folder;
with no PATH the tool lints the current folder. Common runs:

```shell
{{tool}}
{{tool}} src docs/a.yaml
{{tool}} -f json .
{{tool}} -d relaxed --strict .
{{tool}} --list-files
{{tool}} --fix --dry-run
{{tool}} --fix
```

They lint the current folder; lint a folder and a file (full example:
[[#lint-directory]]); give a report that a program can read; use the relaxed
preset, where --strict gives exit code 2 when only warnings were found; show
what is selected, without linting; preview the fixes; and write them (more in [[fixing]]).

## Options

- -c, --config FILE: Use this configuration file (more in [[configuration]]).
- -d, --config-data DATA: Use a preset (`default`, `relaxed`) or YAML text.
- -f, --format FORMAT: `auto` (default), `standard`, `parsable`, `github`, or `json`.
- -s, --strict: Exit with code 2 when only warnings were found.
- --no-warnings: Do not report warnings.
- --list-files: List the files that would be linted, and exit.
- --fix: Fix the formatting problems that have a safe fix, in the files.
- --unsafe-fixes: With --fix, also run the unsafe fixes (values, key order, quoted text with line breaks folded).
- --dry-run: With --fix, print the diff of each change and write nothing.
- -v, --version: Print only the version.
- -?, -h, --help: Print the short usage text.
- --silent: Hide console output. Errors still set exit code 1.
- --log FILE: Also write the output to a file. A missing folder is created.
- --validate: Run the self-tests (more in [[self-validation]]).
- --results FILE: Write the self-test results as `.trx` or `.xml`. --result also works.
- --depth N: First heading level of the self-test report, 1 to 6; default 1.

Do not give both -c and -d. --dry-run and --unsafe-fixes need --fix, and
--fix cannot be combined with --list-files; both are usage errors. `auto` is
`github` when `GITHUB_ACTIONS` is `true`, else `standard` (the formats:
[[output-formats]]).

## Exit codes

- 0: No error-level problems (warnings do not count).
- 1: An error-level problem, or a configuration, file, or usage failure.
- 2: Only warnings, and --strict.

The command `help` with an unknown topic also exits 2. After --fix the codes
follow the problems that remain, and --fix --dry-run also exits 1 when a file
would change. --strict and --no-warnings change how warnings count (examples
with the relaxed preset: [[#strict]], [[#no-warnings]]).

## Paths

A folder is searched for YAML files, including hidden folders such as
`.github`. A folder that you name is searched even when it is a symbolic
link; a symbolic link to a folder that is found during the search is not
followed. A path that follows `--` is always a path, even if it starts with
`-`. Options may come in any order.

The configuration file `.yamllint.yaml` is a YAML file too, so --list-files
lists it and the tool lints it like the others (more in [[configuration]]),
and --fix fixes it like the other files.

## Order

--version, when all arguments are valid, prints only the version and skips
everything else. Without it, --help and --validate print a banner and are
handled in that order; every other run lints and prints no banner, so that
the output of -f json stays clean. A clean lint run prints nothing in the
`standard` format.

## Errors

An unknown argument, or an option without its value, prints `Error: ...` and
exits 1 (example: [[#unknown-option]]). These errors are found before
--silent and --log take effect, so they are always printed and never logged.
Errors found later, such as a results file that cannot be written, follow
--silent and --log, and also exit 1. `{{tool}} --silent --log output.log --version`
writes the version to the log file only (example:
[[#silent-log]]).

`help` is a command, not an option, and must be the first argument. --silent
and --log do not apply to it, and an unknown topic exits 2. Run
`{{tool}} help RULE` for the rule in a report.
