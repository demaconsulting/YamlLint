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

YamlLint is being developed as a .NET equivalent of Python's yamllint and yamlfix: it lints YAML files, reading
yamllint-compatible `.yamllint.yaml` configuration, so a project can lint its YAML without installing Python, and
`yamllint --fix` fixes what it can without changing what the YAML loads to.

**Status**: under active development. This version lints with all 23 of yamllint's rules: the line rules
(`line-length`, `trailing-spaces`, `new-line-at-end-of-file`, `new-lines`, and `empty-lines`), the rules for
document markers, spacing, indentation, flow collections, and comments (`document-start`, `document-end`, `colons`,
`commas`, `hyphens`, `indentation`, `braces`, `brackets`, `comments`, and `comments-indentation`), and the rules for
anchors, keys, and values (`anchors`, `key-duplicates`, `key-ordering`, `quoted-strings`, `truthy`, `octal-values`,
`float-values`, and `empty-values`). It also reports YAML that does not parse. All of them have a fix (`--fix`) except
`indentation`, some partly; `--fix` leaves the problems of `indentation`. More fixes are coming.

The diagram below shows the workflow: prepare the YAML files and an optional `.yamllint.yaml`, run `yamllint`
locally, in CI, or from an AI agent, read the problems in one of four formats together with the exit code, and use
them to fix the files, gate a pipeline, or annotate a GitHub pull request.

![YamlLint workflow: prepare YAML files and an optional .yamllint.yaml, run yamllint, get problems in standard,
parsable, github, or json format with an exit code, then fix the files, gate CI, show GitHub annotations, or let AI
agents read the rule help][workflow]

## Features

The project currently provides:

- **YAML Linting**: Lints files and folders with all 23 yamllint rules (lines, document markers, spacing around
  colons, commas, and hyphens, indentation, flow collections, comments, anchors, keys, and values),
  yamllint-compatible configuration (presets,
  `extends`, `ignore`, `yaml-files`, per-rule levels and options), and `# yamllint` directive comments
- **Four Report Formats**: `standard`, `parsable`, `github` (workflow annotations), and `json`, with exit codes
  for CI (`--strict`, `--no-warnings`)
- **YAML Fixing**: `yamllint --fix` repairs the problems that have a fix (spacing, trailing spaces, line endings,
  document markers, comments, and long lines, which it re-wraps), verifies after every pass that the YAML still
  loads to the same data, refuses and reports a fix that would change it, never touches a file that does not parse,
  keeps encoding and line endings, and writes only the files that changed; `--dry-run` shows the diff instead
- **Embeddable Library**: `DemaConsulting.YamlLint` offers the same engine to applications, safe to use from
  many threads and supporting cancellation
- **API Reference**: A generated Markdown API reference in the library package's `api/` folder, organized for
  gradual disclosure so a developer or a coding agent reads one small page at a time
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

The command-line tool is the NuGet package **`DemaConsulting.YamlLint.Tool`** (the command is `yamllint`). Install it in
a local tool manifest, which is the recommended way for a repository, and run it with `dotnet yamllint`:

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
that want to embed YamlLint rather than run the command-line tool (see Using the Library below):

```bash
dotnet add package DemaConsulting.YamlLint
```

## Usage

```bash
# Lint the YAML files of the current directory (no banner; a clean run prints nothing)
yamllint

# Lint a folder and a file
yamllint src/ config.yaml

# Use a specific configuration file, or a preset or inline YAML configuration
yamllint -c ci/yamllint.yaml .
yamllint -d relaxed .

# Choose the report format: standard (default), parsable, github, or json
yamllint -f json .

# Exit with 2 when only warnings are found, or hide warnings
yamllint --strict .
yamllint --no-warnings .

# List the files that would be linted, without linting them
yamllint --list-files .

# Fix the problems that have a fix, or show the changes as a diff without writing (exit 1 if any file would change)
yamllint --fix .
yamllint --fix --dry-run .

# Display version and help
yamllint --version
yamllint --help

# List the built-in help topics, then read one (rule topics explain each problem)
yamllint help
yamllint help getting-started
yamllint help line-length

# Run self-validation, and save the results (--result is an accepted alias for --results)
yamllint --validate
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
| `--results <file>`, `--result <file>` | Write results to `.trx` (TRX) or `.xml` (JUnit XML) file. |
| `--depth <#>` | Set heading depth for markdown output (default: 1) |
| `--log <file>` | Write output to log file |
| `--` | End of options; the arguments that follow are paths |

## Configuration

YamlLint reads the configuration format of Python's yamllint. When no option names a configuration, the tool
searches the current directory and then its parents for `.yamllint.yaml`, `.yamllint.yml`, or `.yamllint` (the
nearest folder wins) and uses the `default` preset when it finds none. `-c <file>` uses one file, and `-d` takes a
preset name or the YAML text of a configuration. A configuration without `extends` starts with no rule enabled,
so begin it with `extends: default`:

```yaml
extends: default

# Files to skip: .gitignore patterns, relative to this file
ignore: |
  generated/
  *.min.yaml

rules:
  line-length:
    max: 120
    level: warning
  trailing-spaces: disable
```

The configuration keys are `extends` (`default`, `relaxed`, or another file), `rules`, `ignore`,
`ignore-from-file`, `yaml-files` (default `*.yaml`, `*.yml`, `.yamllint`), and `locale`. A rule is set to `enable`,
`disable`, or a mapping with `level` (`error` or `warning`), its options, and a per-rule `ignore`. Every error in
a configuration is listed with its line and column, and nothing is linted until the configuration is fixed.

To accept one known exception, add a directive comment to the file: `# yamllint disable-line rule:line-length`
for a line, `# yamllint disable` and `# yamllint enable` (optionally with `rule:<id>` words) for a range, and
`# yamllint disable-file` on the first line for the whole file.

## Supported Rules

These 23 rules report problems in this version, and each has a help topic (`yamllint help <rule>`):

| Rule | Checks | Level in `default` |
| --- | --- | --- |
| `line-length` | Lines longer than `max` (default 80) characters | error |
| `trailing-spaces` | Spaces or tabs at the end of a line | error |
| `new-line-at-end-of-file` | A missing line break at the end of the file | error |
| `new-lines` | Line break style (`unix`, `dos`, or `platform`) | error |
| `empty-lines` | Too many blank lines (also at the start and end) | error |
| `document-start` | A document that has no `---` marker (or has one, with `present: false`) | warning |
| `document-end` | A document that has no `...` marker (or has one, with `present: false`) | disabled |
| `colons` | Too many spaces before or after a colon, or after a question mark | error |
| `commas` | Too many spaces before a comma, too few or too many after it | error |
| `hyphens` | Too many spaces after the hyphen of a list entry | error |
| `indentation` | Lines that are not indented consistently (options `spaces`, `indent-sequences`) | error |
| `braces` | Forbidden flow mappings, or spaces inside `{` and `}` | error |
| `brackets` | Forbidden flow sequences, or spaces inside `[` and `]` | error |
| `comments` | A comment without a space after `#`, or too close to its content | warning |
| `comments-indentation` | A comment that is not indented like the content around it | warning |
| `truthy` | Plain `yes`, `no`, `on`, `off`, and other spellings of booleans that are not allowed | warning |
| `octal-values` | Plain numbers such as `010` and `0o10` that a loader may read as octal | disabled |
| `float-values` | Floats such as `.5`, `10e-6`, `.nan`, and `.inf`, when an option forbids them | disabled |
| `empty-values` | Mapping values and list entries with no content | disabled |
| `anchors` | Aliases of undeclared anchors, repeated anchors, and (with an option) unused anchors | error |
| `key-duplicates` | A key that a mapping has more than once | error |
| `key-ordering` | Mapping keys that are not in alphabetical order | disabled |
| `quoted-strings` | Strings that are not quoted (or not quoted as the options require) | disabled |

In addition, the always-on `syntax` problem reports YAML that cannot be parsed.

The rule `indentation` is not yet fixable: `yamllint --fix` leaves its problems and reports them.
`yamllint help rules` always shows what the installed version checks and fixes.

The rules read the same YAML tokens as yamllint, with a few known differences, such as files that do not parse,
which are checked only up to the error; see the user guide.

## Fixing

`yamllint --fix` fixes the problems that have a fix, so that no manual cleanup is needed for them, and reports the
rest. It loops: lint, apply the fixes of the pass at once, check that the YAML loads to the same data as before
(YAML 1.1, like yamllint's loader: `yes` and `true` are the same value, a plain `8` and a quoted `"8"` are not),
and repeat until no fixable problem is left. A pass that would change the data is not applied; its fixes are
listed as `not fixed`. A file that does not parse is never changed. Encoding, byte order mark, and line endings are
kept, a file is written (through a temporary file in its folder) only when its text changed, and a rule that is
disabled, ignored for the file, or switched off by a `# yamllint` directive does not change anything.

| Rule | Fixable | What is fixed, and what is left |
| --- | --- | --- |
| `trailing-spaces` | partial | Trailing whitespace is removed, except inside block scalars (it is their value) |
| `new-line-at-end-of-file`, `new-lines` | yes | The line break is added; every line gets the expected terminator |
| `empty-lines` | partial | Surplus blank lines are removed, except where they are part of a scalar |
| `document-start`, `document-end` | partial | Markers are added or removed; a marker that separates documents stays |
| `colons`, `commas`, `hyphens` | yes | Gaps are set to the allowed number of spaces; nested blocks move with a hyphen |
| `braces`, `brackets` | partial | Spaces inside are fixed; `forbid` findings are left |
| `comments`, `comments-indentation` | yes | Missing spaces are added; comments are re-indented |
| `line-length` | partial | Wraps comments, scalars, and flow collections; see the details below |
| `indentation` | no | Not yet fixable; the problems are reported and left |
| `truthy` | yes | `yes`, `On`, and `off` become `true`, `true`, and `false` (the first allowed word with the same meaning) |
| `octal-values` | partial | `010` becomes `8`, and `0o10` becomes `'0o10'`, the values that YAML 1.1 loads; not in a `%YAML 1.2` document |
| `float-values` | partial | `.5` becomes `0.5` and `1.0e-3` becomes `0.001`; `.nan`, `.inf`, and numbers that YAML 1.1 reads as text are left |
| `empty-values` | partial | `null` is written after the colon or hyphen; the key of `{key:}` is left |
| `key-duplicates` | partial | The last entry of a repeated key is kept and the entries before it are removed; merge keys are left |
| `key-ordering` | partial | The entries of a mapping are sorted with their comments; the order of keys is the one change to the data |
| `quoted-strings` | partial | Quotes are added, changed, or removed with the value kept; values that the allowed quotes cannot hold are left |
| `anchors` | partial | A repeated anchor is renamed with its aliases and an unused anchor is removed; undeclared aliases are left |

For `line-length`, comments are re-wrapped, scalars are wrapped at spaces, flow collections are split after commas,
and a value that cannot be wrapped is rewritten as a double-quoted scalar; long keys, aliases, and comments that are
lists, URLs, or directives are left.

`yamllint --fix --dry-run` shows the changes as a unified diff, writes nothing, and exits 1 when any file would
change, so it can gate a pipeline. With `--format json`, every problem has a `fixable` field and a fix run adds a
`fix` object. See `yamllint help fixing`, and the library entry point `YamlFixer` in the
`DemaConsulting.YamlLint.Fixing` namespace.

## Output Formats and Exit Codes

Problems are reported in the format of `--format`:

```text
bad.yaml:2:11: [error] trailing spaces (trailing-spaces)
bad.yaml:3:81: [error] line too long (98 > 80 characters) (line-length)
```

The example is the `parsable` format. `standard` groups the problems by file with a summary, `github` prints
`::error file=...` workflow annotations, and `json` prints one document with a `summary`, the `problems` (each with
a `helpCommand` that explains its rule), the `failures`, and `help` pointers.

| Exit code | Meaning |
| --- | --- |
| 0 | No error-level problem (warnings do not fail the run unless `--strict` is given) |
| 1 | Error-level problems, a configuration error, a file that could not be read, or a wrong command line |
| 2 | Only warnings were found and `--strict` is set (`yamllint help` also uses 2 for an unknown topic) |

## Using YamlLint with AI Agents

An agent that has only the installed tool can learn it from the tool itself: `yamllint help` lists the topics,
`yamllint help <topic>` prints one with runnable examples, `yamllint help --search <words>` finds a topic, and
`--json` prints any help answer as JSON. Run the linter with `--format json`: every problem names its rule and carries
a `helpCommand` such as `yamllint help line-length`, which explains the rule and how to fix the file.

## Using the Library

The `DemaConsulting.YamlLint` package performs the same linting without the command line. `YamlLinter` is the entry
point. `SettingsResolver` finds and loads the configuration that applies to a directory exactly as the tool does (an
explicit file or data, else the nearest `.yamllint`, `.yamllint.yaml`, or `.yamllint.yml` of the directory or its
parents, else the defaults) and gives the `SettingsRoot` that the ignore patterns are relative to. Configuration errors
and unreadable files are returned in the results rather than thrown:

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

`YamlLinter.LintText` lints a string. The settings, results, and the linter are immutable or stateless, so one
settings instance can be used from many threads at once, and `LintFilesAsync` honors its `CancellationToken` by
throwing `OperationCanceledException` (it may be a `TaskCanceledException`); a token that is already canceled cancels
the run before any file is checked. Files are linted in a deterministic order: the paths in the order given, and the
files below a folder in ordinal order of their relative path.

`YamlFixer` (namespace `DemaConsulting.YamlLint.Fixing`) fixes with the same settings: `FixText` fixes a string and
gives a `FixedFile` (the text before and after, the applied and refused fixes, the remaining problems, and
`ToUnifiedDiff()`), and `FixFilesAsync` fixes the files of a `FixFilesRequest` and writes the ones that changed
(`WriteChanges = false` is a dry run). `LintProblem.Fixable` tells for every problem of a lint run whether the fixer
has a fix for it:

```csharp
using DemaConsulting.YamlLint.Configuration;
using DemaConsulting.YamlLint.Fixing;

FixedFile fixedFile = YamlFixer.FixText("key:   value   \n", "config/app.yaml", YamlLintSettings.Default);
Console.Write(fixedFile.FixedText); // key: value
```

### API Reference

The API reference ships **inside the `DemaConsulting.YamlLint` NuGet package**, in the package's `api/` folder, as
Markdown generated from the XML doc comments by [ApiMark][link-apimark] and organized for gradual disclosure, so a
developer or a coding agent can read one small page at a time. Start at `api/api.md` (the index, one row per
namespace), open a namespace page for an overview, the common usage steps, and a complete example, then follow the
links to type and member pages. For example, `DemaConsulting.YamlLint.Linting` shows the whole path from configuration
discovery to an exit code, and `DemaConsulting.YamlLint.Configuration` shows how to resolve, load, and change
settings. To read it from a restored package, open the package folder in the NuGet global-packages cache (for example
`~/.nuget/packages/demaconsulting.yamllint/<version>/api/api.md`), or unzip the `.nupkg`. The same files are in the
repository's source tree at `src/DemaConsulting.YamlLint/api/` after a build, and the XML documentation file that
IntelliSense uses ships next to the assembly.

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
✓ YamlLintTool_FixRepairsProblems - Passed

Total Tests: 6
Passed: 6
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
- **`YamlLintTool_FixRepairsProblems`** - `--fix` removes the trailing spaces from a file and wraps its long line,
  exits with code 0, and the fixed file lints clean.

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

The development tool `tools/YamlLint.Verify` (not shipped) compares the library with Python yamllint over a corpus of
real-world YAML and checks that fixes keep the data and comments; see
[CONTRIBUTING.md](https://github.com/demaconsulting/YamlLint/blob/main/CONTRIBUTING.md) for how to run it.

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
[link-apimark]: https://github.com/demaconsulting/ApiMark
