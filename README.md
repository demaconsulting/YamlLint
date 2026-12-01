# YamlLint

[![GitHub forks][badge-forks]][link-forks]
[![GitHub stars][badge-stars]][link-stars]
[![GitHub contributors][badge-contributors]][link-contributors]
[![License][badge-license]][link-license]
[![Build][badge-build]][link-build]
[![Quality Gate][badge-quality]][link-quality]
[![Security][badge-security]][link-security]
[![NuGet][badge-nuget]][link-nuget]

YamlLint is a YAML linter and fixer for .NET, delivered as the `DemaConsulting.YamlLint` .NET library and the
`DemaConsulting.YamlLint.Tool` .NET tool (command `yamllint`), which is a thin command-line front-end over the
library.

**Status**: under active development. YamlLint is being developed as a .NET equivalent of Python's yamllint and
yamlfix: it will lint and fix YAML files, reading yamllint-compatible `.yamllint.yaml` configuration. These
capabilities are not yet implemented; the library currently contains only the package skeleton, and the tool
provides the command-line scaffolding described below.

The diagram below is a placeholder workflow diagram: replace its TODO boxes (in `docs/images/workflow.svg`,
then re-render `docs/images/workflow.png`) to show how users prepare inputs, run your tool, get its outputs,
and use them.

![Placeholder workflow diagram: replace the TODO boxes to show how users prepare inputs, run your tool, get
its outputs, and use them][workflow]

## Features

The project currently provides:

- **Standardized Command-Line Interface**: Context class handling common arguments
  (`--version`, `--help`, `--silent`, `--validate`, `--results`, `--depth`, `--log`)
- **Self-Validation**: Built-in validation tests with TRX/JUnit output
- **Built-in Help**: `yamllint help` serves Markdown help cards ([DemaConsulting.HelpCards][link-helpcards])
  with runnable examples, search, and JSON output for AI agents
- **Multi-Platform Support**: Builds and runs on Windows, Linux, and macOS
- **Modern Runtime Support**: The library targets .NET 10 and .NET 11; the tool targets .NET 10
- **Comprehensive CI/CD**: GitHub Actions workflows with quality checks, builds, and
  integration tests
- **Linting Enforcement**: LintMark, TextLint, and yamllint enforced on every CI run
- **Continuous Compliance**: Compliance evidence generated automatically on every CI run, following
  the [Continuous Compliance][link-continuous-compliance] methodology
- **SonarCloud Integration**: Quality gate and security analysis on every build
- **Documentation Generation**: Automated build notes, user guide, code quality reports,
  requirements, justifications, and trace matrix
- **Requirements Traceability**: Requirements linked to passing tests with auto-generated trace matrix

## Installation

Install the tool globally using the .NET CLI:

```bash
dotnet tool install -g DemaConsulting.YamlLint.Tool
```

> **Note**: Python's `yamllint` uses the same command name. If both are installed globally, the one earlier on
> `PATH` runs. To avoid ambiguity, install this tool in a local tool manifest
> (`dotnet new tool-manifest`, then `dotnet tool install DemaConsulting.YamlLint.Tool`) and run it with
> `dotnet yamllint`, or install it with `--tool-path <dir>` and run it by full path.

The reusable library is published separately as the `DemaConsulting.YamlLint` NuGet package, for applications
that want to embed YamlLint (the library currently contains only the package skeleton; its API will grow as the
linting and fixing capabilities are added):

```bash
dotnet add package DemaConsulting.YamlLint
```

## Usage

```bash
# Default behavior (no arguments) — lints the YAML files of the current directory, without a banner
yamllint

# Display version
yamllint --version

# Display help
yamllint --help

# List the built-in help topics, then read one
yamllint help
yamllint help getting-started

# Run self-validation
yamllint --validate

# Save validation results (--result is an accepted alias for --results)
yamllint --validate --results results.trx
yamllint --validate --result results.xml

# Set heading depth for embedded validation output
yamllint --validate --depth 2

# Silent mode with logging
yamllint --silent --log output.log
```

## Command-Line Options

| Option | Description |
| --- | --- |
| `-v`, `--version` | Display version information |
| `-?`, `-h`, `--help` | Display help message |
| `--silent` | Suppress console output |
| `--validate` | Run self-validation |
| `--results <file>`, `--result <file>` | Write results to `.trx` (TRX) or `.xml` (JUnit XML) file. |
| `--depth <#>` | Set heading depth for markdown output (default: 1) |
| `--log <file>` | Write output to log file |

## Error Handling

Unrecognized arguments cause the tool to print an error message to standard error and exit
with a non-zero exit code. For example:

```text
Error: Unsupported argument '--unknown'
```

This behavior enables CI/CD pipelines to detect and surface misconfiguration failures
automatically.

## Self Validation

Running self-validation produces a report containing the following information:

```text
# DEMA Consulting YamlLint Tool

| Information         | Value                                              |
| :------------------ | :------------------------------------------------- |
| Tool Version        | <version>                                          |
| Machine Name        | <machine-name>                                     |
| OS Version          | <os-version>                                       |
| DotNet Runtime      | <dotnet-runtime-version>                           |
| Time Stamp          | <timestamp> UTC                                    |

✓ YamlLintTool_VersionDisplay - Passed
✓ YamlLintTool_HelpDisplay - Passed
✓ YamlLintTool_LintDetectsProblems - Passed
✓ YamlLintTool_LintAcceptsCleanFile - Passed
✓ YamlLintTool_LintHonorsConfiguration - Passed

Total Tests: 5
Passed: 5
Failed: 0
```

Each test in the report proves:

- **`YamlLintTool_VersionDisplay`** - `--version` outputs a valid version string.
- **`YamlLintTool_HelpDisplay`** - `--help` outputs usage and options information.
- **`YamlLintTool_LintDetectsProblems`** - linting a file with trailing spaces and a line over 80 characters
  reports both problems and exits with code 1.
- **`YamlLintTool_LintAcceptsCleanFile`** - linting a clean file reports nothing and exits with code 0.
- **`YamlLintTool_LintHonorsConfiguration`** - a configuration file that makes `line-length` a warning and
  disables `trailing-spaces`, with `--strict`, reports only the warning and exits with code 2.

Use `--depth <#>` to control the heading level of the validation output (default: `1`).
This is useful when embedding validation output into a larger markdown document:

```bash
# Embed validation at heading level 2
yamllint --validate --depth 2
```

See the [User Guide][link-guide] for more details on the self-validation tests.

On validation failure the tool will exit with a non-zero exit code.

## Documentation

Generated documentation includes:

- **Build Notes**: Release information and changes
- **User Guide**: Comprehensive usage documentation
- **Code Quality Report**: CodeQL and SonarCloud analysis results
- **Requirements**: Functional and non-functional requirements
- **Requirements Justifications**: Detailed requirement rationale
- **Trace Matrix**: Requirements to test traceability

## Contributing

See [CONTRIBUTING.md](https://github.com/demaconsulting/YamlLint/blob/main/CONTRIBUTING.md) for
guidelines on reporting bugs, suggesting features, and submitting pull requests.

## License

Copyright (c) DEMA Consulting. Licensed under the MIT License. See [LICENSE][link-license] for details.

By contributing to this project, you agree that your contributions will be licensed under the MIT License.

<!-- Badge References -->
[workflow]: https://raw.githubusercontent.com/demaconsulting/YamlLint/main/docs/images/workflow.png
[badge-forks]: https://img.shields.io/github/forks/demaconsulting/YamlLint?style=plastic
[badge-stars]: https://img.shields.io/github/stars/demaconsulting/YamlLint?style=plastic
[badge-contributors]: https://img.shields.io/github/contributors/demaconsulting/YamlLint?style=plastic
[badge-license]: https://img.shields.io/github/license/demaconsulting/YamlLint?style=plastic
[badge-build]: https://img.shields.io/github/actions/workflow/status/demaconsulting/YamlLint/build_on_push.yaml?style=plastic
[badge-quality]: https://sonarcloud.io/api/project_badges/measure?project=demaconsulting_YamlLint&metric=alert_status
[badge-security]: https://sonarcloud.io/api/project_badges/measure?project=demaconsulting_YamlLint&metric=security_rating
[badge-nuget]: https://img.shields.io/nuget/v/DemaConsulting.YamlLint.Tool?style=plastic

<!-- Link References -->
[link-forks]: https://github.com/demaconsulting/YamlLint/network/members
[link-stars]: https://github.com/demaconsulting/YamlLint/stargazers
[link-contributors]: https://github.com/demaconsulting/YamlLint/graphs/contributors
[link-license]: https://github.com/demaconsulting/YamlLint/blob/main/LICENSE
[link-build]: https://github.com/demaconsulting/YamlLint/actions/workflows/build_on_push.yaml
[link-quality]: https://sonarcloud.io/dashboard?id=demaconsulting_YamlLint
[link-security]: https://sonarcloud.io/dashboard?id=demaconsulting_YamlLint
[link-nuget]: https://www.nuget.org/packages/DemaConsulting.YamlLint.Tool
[link-guide]: https://github.com/demaconsulting/YamlLint/blob/main/docs/user_guide/introduction.md
[link-continuous-compliance]: https://github.com/demaconsulting/ContinuousCompliance
[link-helpcards]: https://www.nuget.org/packages/DemaConsulting.HelpCards
