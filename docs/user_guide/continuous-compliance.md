# Continuous Compliance and Self-Validation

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

On validation failure the tool exits with a non-zero exit code. The topic `yamllint help self-validation` describes the
same checks.
