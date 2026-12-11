# Usage

This chapter covers linting from the command line, the options, the report formats, and the exit codes. Fixing is
described in *Fixing Files*, and the configuration in *Configuration*. The examples use the global command `yamllint`,
except the CI example, which uses `dotnet yamllint`; with a local tool manifest, run `dotnet yamllint` instead (see
*Installation*).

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

There are 33 topics: `getting-started`, `command-line`, `configuration`, `directives`, `output-formats`, `rules`,
`syntax`, `fixing`, `migration` (for projects that move from Python yamllint and yamlfix), `self-validation`, and one
for each of the 23 rules, named like the rule. Every rule that appears in a report has a topic with the rule's name: it
says what the rule checks, lists its options with their defaults, shows a failing and a corrected example, and explains
how to fix the problem. The `rules` topic lists all 23 yamllint rules and whether `--fix` fixes them (yes, partial,
unsafe with `--unsafe-fixes`, or no), and `syntax`
explains the problem that is reported for YAML that cannot be parsed. `--tag rule` lists the rule topics.

Add `--search <words>` to find a topic, `--example <name>` to print one example of a topic, and
`--json` to get any help answer as JSON. `help` is a command, not an option: it must be the first
argument, and `--silent` and `--log` do not apply to it. It exits with code 0 on success, and with
code 2 after printing a hint for an unknown topic or a wrong help argument.

## Command-Line Options

The following command-line options are supported:

| Option | Description |
| --- | --- |
| `[paths...]` | Files and folders to lint (default: the current directory) |
| `-c`, `--config <file>` | Use this configuration file |
| `-d`, `--config-data <data>` | Use a preset (`default`, `relaxed`) or YAML configuration text; not with `-c` |
| `-f`, `--format <format>` | Report format: `auto`, `standard`, `parsable`, `github`, or `json` (default: `auto`) |
| `-s`, `--strict` | Exit with code 2 when only warnings are found |
| `--no-warnings` | Do not report warnings |
| `--list-files` | List the files that would be linted, and exit |
| `--fix` | Fix formatting problems with a safe fix, never changing a value; the exit code follows what remains |
| `--dry-run` | With `--fix`: show the changes as a unified diff and write nothing; exit 1 when any file would change |
| `--unsafe-fixes` | With `--fix`: also run the unsafe fixes (value and key-order rewrites); review the result |
| `-v`, `--version` | Display version information |
| `-?`, `-h`, `--help` | Display help message |
| `--silent` | Suppress console output |
| `--validate` | Run self-validation |
| `--results <file>`, `--result <file>` | Write validation results to file (TRX or JUnit format) |
| `--depth <#>` | Set heading depth for markdown output (default: 1) |
| `--log <file>` | Write output to log file |
| `--` | End of options; the arguments that follow are paths |

`--dry-run` and `--unsafe-fixes` need `--fix`, `--fix` cannot be combined with `--list-files`, and `-c` cannot be
combined with `-d`; these
are usage errors. `--log` and `--results` create the folder of their file when it does not exist.

## Silent Mode and Logging

Suppress console output, which keeps the exit code, or write the output to a log file as well:

```bash
yamllint --silent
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
take effect, so they are always printed and never logged. Errors found later, such as a results
file that cannot be written, follow `--silent` and `--log`: they are hidden from the console by
`--silent`, written to the log file by `--log`, and still give exit code 1.

## Output Formats

Select the report format with `-f` (`--format`):

| Format | Output |
| --- | --- |
| `auto` | `github` when the environment variable `GITHUB_ACTIONS` is `true`, otherwise `standard` (default) |
| `standard` | Problems grouped by file with a summary and pointers to the rule help |
| `parsable` | One line per problem: `file:line:column: [level] message (rule)` |
| `github` | One workflow annotation per problem: `::error file=...,line=...,col=...,title=<rule>::message` |
| `json` | One JSON document, see below |

The `json` document has a `summary` (`filesChecked`, `errors`, `warnings`, `unsafeFixable`, `failures`, `exitCode`,
`strict`), the
`problems` (`file`, `line`, `column`, `level`, `rule`, `message`, `fixable`, `unsafeFixable`, and `helpCommand`, the
command that explains the rule), the `failures` (configuration and file errors), and `help` pointers (`index` and
`rules`). `fixable` says that a plain `--fix` has a fix for the problem, and `unsafeFixable` that only
`--fix --unsafe-fixes` has one; the summary counts the latter. The standard format says the same after its summary,
for example `2 problems can be fixed with --fix --unsafe-fixes (...)`.

The Python yamllint also chooses a colored format on a terminal for `auto`; YamlLint has no colored format, so `auto`
only chooses between `github` and `standard`. Under GitHub Actions this tool needs only `GITHUB_ACTIONS=true`, which
every workflow run sets; the Python tool also requires `GITHUB_WORKFLOW`.

`--no-warnings` leaves the warnings out of the report and of the counts.

## Exit Codes

| Exit code | Meaning |
| --- | --- |
| 0 | No error-level problem; warnings do not fail the run unless `--strict` is given |
| 1 | Error-level problems, a configuration error, a file that could not be read, or a wrong command line |
| 2 | Only warnings were found and `--strict` is set (`yamllint help` also uses 2 for an unknown topic) |

With `--fix`, the exit code follows the problems that remain, and `--fix --dry-run` also exits 1 when any file would
change.

## Using YamlLint in CI

A pipeline step only needs the tool and the exit code. In GitHub Actions the default `auto` format is `github`, which
turns each problem into an annotation on the changed file. With the tool in a committed local tool manifest (see
*Installation*), the steps restore the tool and run it as `dotnet yamllint`:

```yaml
- name: Restore the tools of the tool manifest
  run: dotnet tool restore
- name: Lint YAML
  run: dotnet yamllint --strict .
```
