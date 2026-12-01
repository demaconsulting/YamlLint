# Introduction

The workflow below is a placeholder: replace its TODO boxes to show how users prepare inputs, run your
tool locally or in a CI pipeline, get its outputs, and use them.

![Placeholder workflow diagram: replace the TODO boxes to show how users prepare inputs, run your tool, get
its outputs, and use them](workflow.svg)

## Purpose

YamlLint is a YAML linter and fixer for .NET, delivered as the `DemaConsulting.YamlLint` .NET library and the
`DemaConsulting.YamlLint.Tool` .NET tool (command `yamllint`), which is a thin command-line front-end over the
library. It is being developed as a .NET equivalent of Python's yamllint and yamlfix, reading
yamllint-compatible `.yamllint.yaml` configuration. The linting and fixing capabilities are not yet
implemented; the library currently contains only the package skeleton, and the tool provides the command-line
scaffolding documented in this guide.

## Scope

This user guide covers:

- Installation instructions
- Usage examples for common tasks
- The built-in `yamllint help` command
- Command-line options reference
- Practical examples for various scenarios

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

Install the tool globally using the .NET CLI:

```bash
dotnet tool install -g DemaConsulting.YamlLint.Tool
```

> **Note**: Python's `yamllint` uses the same command name. If both are installed globally, the one earlier on
> `PATH` runs. To avoid ambiguity, install this tool in a local tool manifest
> (`dotnet new tool-manifest`, then `dotnet tool install DemaConsulting.YamlLint.Tool`) and run it with
> `dotnet yamllint`, or install it with `--tool-path <dir>` and run it by full path.

The reusable library is published separately as the `DemaConsulting.YamlLint` NuGet package, for applications
that want to embed YamlLint rather than run the command-line tool. The library currently contains only the
package skeleton; its API will grow as the linting and fixing capabilities are added.

```bash
dotnet add package DemaConsulting.YamlLint
```

# Usage

## Display Version

Display the tool version:

```bash
yamllint --version
```

## Default Behavior

When invoked with no arguments, the tool lints the YAML files of the current directory (using the
nearest `.yamllint`, `.yamllint.yaml`, or `.yamllint.yml` file, or the default settings) and prints
only the problems it finds, without a banner. A clean run prints nothing:

```bash
yamllint
```

Pass files or directories to lint them instead, and select the report format with `--format`:

```bash
yamllint src/ config.yaml
yamllint --format json .
```

The exit code is 0 when no error-level problem was found, 1 for error-level problems and for
configuration or file failures, and 2 when only warnings were found and `--strict` is set.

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

Every rule that appears in a report has a topic with the rule's name: it says what the rule checks, lists
its options with their defaults, shows a failing and a corrected example, and explains how to fix the
problem. The `rules` topic lists all 23 yamllint rules and which of them are checked, and `syntax` explains
the problem that is reported for YAML that cannot be parsed. `--tag rule` lists the rule topics.

Add `--search <words>` to find a topic, `--example <name>` to print one example of a topic, and
`--json` to get any help answer as JSON. `help` is a command, not an option: it must be the first
argument, and `--silent` and `--log` do not apply to it. It exits with code 0 on success, and with
code 2 after printing a hint for an unknown topic or a wrong help argument.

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

Total Tests: 5
Passed: 5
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
| `-v`, `--version` | Display version information |
| `-?`, `-h`, `--help` | Display help message |
| `--silent` | Suppress console output |
| `--validate` | Run self-validation |
| `--results <file>`, `--result <file>` | Write validation results to file (TRX or JUnit format) |
| `--depth <#>` | Set heading depth for markdown output (default: 1) |
| `--log <file>` | Write output to log file |

# Examples

## Example 1: Basic Usage

```bash
yamllint
```

## Example 2: Self-Validation with Results

```bash
yamllint --validate --results validation-results.trx
```

## Example 3: Silent Mode with Logging

```bash
yamllint --silent --log tool-output.log
```

## References

N/A
