---
title: Output formats and exit codes
summary: The four report formats, the JSON fields, and what each exit code means.
aliases:
  - auto
  - github-actions
  - formats
  - format
  - output
  - report
  - json
  - exit-codes
  - exit-code
tags:
  - reference
order: 5
see-also:
  - rules
  - command-line
  - configuration
  - fixing
examples:
  - name: file
    kind: source
    language: yaml
    save-as: bad.yaml
    description: A file with one error, a line of 98 characters.
    content: |
      ---
      description: This sentence has many separate words, so this line is longer than eighty characters.
  - name: standard
    kind: command
    language: shell
    description: The format for people, and the default outside GitHub Actions. Exits 1.
    content: '{{tool}} -f standard bad.yaml'
    exit: 1
    expect: '2:81  error    line too long (98 > 80 characters)  (line-length)'
  - name: parsable
    kind: command
    language: shell
    description: One line for each problem, for scripts. Exits 1.
    content: '{{tool}} -f parsable bad.yaml'
    exit: 1
    expect: 'bad.yaml:2:81: [error] line too long (98 > 80 characters) (line-length)'
  - name: github
    kind: command
    language: shell
    description: GitHub Actions annotations. Exits 1.
    content: '{{tool}} -f github bad.yaml'
    exit: 1
    expect: '::error file=bad.yaml,line=2,col=81,title=line-length::'
  - name: json
    kind: command
    language: shell
    description: One JSON object, for agents and tools. Exits 1.
    content: '{{tool}} -f json bad.yaml'
    exit: 1
    expect: '"rule": "line-length"'
  - name: warning
    kind: command
    language: shell
    description: The relaxed preset makes this line a warning. Exits 0.
    content: '{{tool}} -d relaxed bad.yaml'
    expect: 'warning'
  - name: strict
    kind: command
    language: shell
    description: With --strict a warning gives exit code 2.
    content: '{{tool}} -d relaxed --strict bad.yaml'
    exit: 2
    expect: 'warning'
  - name: no-warnings
    kind: command
    language: shell
    description: With --no-warnings the warning is hidden and does not count. Exits 0.
    content: '{{tool}} -d relaxed --strict --no-warnings bad.yaml'
---
Choose the format with `-f` or `--format`. The default, `auto`, is `github`
when the environment variable `GITHUB_ACTIONS` is `true` (as in a GitHub
Actions step) and `standard` otherwise. The Python `yamllint` also chooses a
colored format on a terminal; this tool has no colored format. A clean run prints nothing in
`standard`, `parsable`, and `github`, and prints an object with empty lists in
`json`. Problems go to the standard output; configuration and file errors
also go to the error output.

**standard**, for people:

```text
bad.yaml
  2:81  error    line too long (98 > 80 characters)  (line-length)

1 problem: 1 error, 0 warnings in 1 file
Rule help: yamllint help line-length
All help topics: yamllint help
```

**parsable**: `file:line:column: [level] message (rule)`, one for each
problem, with no summary:

```text
bad.yaml:2:81: [error] line too long (98 > 80 characters) (line-length)
```

**github**: a workflow command for each problem, so that GitHub Actions
marks the line in the pull request:

```text
::error file=bad.yaml,line=2,col=81,title=line-length::line too long (98 > 80 characters) (line-length)
```

**json**: use it when you are an agent or a program. This is the shape:

```json
{
  "tool": "yamllint",
  "version": "<tool version>",
  "summary": { "filesChecked": 1, "errors": 1, "warnings": 0, "unsafeFixable": 0, "failures": 0,
               "exitCode": 1, "strict": false },
  "problems": [
    { "file": "bad.yaml", "line": 2, "column": 81, "level": "error", "rule": "line-length",
      "message": "line too long (98 > 80 characters)", "fixable": true, "unsafeFixable": false,
      "helpCommand": "yamllint help line-length" }
  ],
  "failures": [],
  "help": { "index": "yamllint help", "rules": "yamllint help rules" }
}
```

| Field | Meaning |
| --- | --- |
| `problems[].file`, `line`, `column` | Where: path with `/`, 1-based line and column. |
| `problems[].level` | `error` or `warning`. |
| `problems[].rule` | The rule id, or `syntax`. Run `yamllint help <rule>`. |
| `problems[].fixable` | `true` when a plain `--fix` has a fix for the problem, `false` otherwise. |
| `problems[].unsafeFixable` | `true` when only `--fix --unsafe-fixes` has a fix; never with `fixable`. |
| `summary.unsafeFixable` | The number of problems with `unsafeFixable: true`. |
| `problems[].helpCommand` | The exact command that explains the rule. |
| `failures[]` | Errors that are not problems: `kind` is `configuration` or `file`. |
| `summary.exitCode` | The exit code of this run. |
| `fix` | Only in the report of `--fix`: what was fixed, per file; see below. |

**The `fix` object.** A run with `--fix` adds `fix` after `summary`, with
`dryRun`, `filesChanged`, `applied`, and `files`. Each file that changed or had
a refused fix has `file`, `changed`, `written`, `applied`, `passes`,
`reachedPassLimit`, and `refused` (a list of `rule`, `line`, `column`,
`message`, and `reason`). With `--dry-run` a changed file also has `diff`, the
unified diff as text, and `written` is `false`. The `problems` of a fix run are
the ones that remain. The text formats print the same problems, after a line
for each changed file; see [[fixing]].

The JSON object is written even when the configuration is wrong, so you can
always parse the standard output. `version` is the version of the tool that
wrote the report, the same text that `yamllint --version` prints (a
placeholder is shown above, because it changes with each release). The shape
of the other fields does not depend on it.

**Exit codes.**

| Code | Meaning |
| --- | --- |
| `0` | No error-level problems. Warnings may exist. |
| `1` | An error-level problem, or a configuration, file, or usage failure. |
| `2` | Only warnings were found, and `--strict` was given. |

After `--fix` the codes follow the problems that remain, and `--fix --dry-run`
also exits `1` when a file would change.

`--no-warnings` hides warning problems; they no longer count for `--strict`.
A missing path is reported as a failure and the other files are still
linted. Run `yamllint help <rule>` for each rule id in the report: it tells
you how to fix that problem. See [[rules]] and [[configuration]].
