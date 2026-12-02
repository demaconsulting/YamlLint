# ![YamlLint: YAML linting and fixing for .NET][hero]

[![GitHub forks][badge-forks]][link-forks]
[![GitHub stars][badge-stars]][link-stars]
[![GitHub contributors][badge-contributors]][link-contributors]
[![License][badge-license]][link-license]
[![Build][badge-build]][link-build]
[![Quality Gate][badge-quality]][link-quality]
[![Security][badge-security]][link-security]
[![NuGet][badge-nuget]][link-nuget]

YamlLint is a .NET replacement for Python's yamllint and yamlfix. It lints and fixes YAML with all 23 yamllint rules,
reads the same `.yamllint.yaml` configuration, and needs no Python. It is delivered as the `DemaConsulting.YamlLint`
library and the `DemaConsulting.YamlLint.Tool` .NET tool (command `yamllint`).

The diagram below shows the workflow: you give YamlLint YAML files and optional settings, run it locally, in CI, or
from an AI agent, and use its problems, fixes, and exit code.

![YamlLint workflow in four steps. Prepare inputs: YAML files, an optional .yamllint.yaml, the yaml-files patterns, and
yamllint comment directives. Run yamllint, optionally with --fix, on files and folders, with a config file or preset, a
report format, and --strict, locally, in CI, or from AI agents. Get the outputs: problems as file:line:col, one of four
formats, a helpCommand in json that names the rule help, and an exit code of 0, 1, or 2. Use them to fix the files with
--fix or by hand, as a CI quality gate, for GitHub annotations, and for AI agents that read the rule help. Tool
qualification evidence comes from yamllint --validate --results results.trx.][workflow]

## Features

YamlLint provides:

- 📏 **All 23 Rules**: Checks every yamllint rule, from line length and spacing to indentation, anchors, and quoting
- 🔧 **Auto-Fix**: `--fix` repairs all 23 rules, 10 fully and 13 partially, and re-wraps long lines
- 🛡️ **Data Guard**: Refuses any fix that would change what the YAML loads to, and never touches broken files
- 👀 **Dry Run**: `--fix --dry-run` previews the fixes as a unified diff and exits 1 when a file would change
- 🔄 **yamllint Compatible**: Reads `.yamllint.yaml` with `extends`, presets, `rules`, `ignore`, and `yaml-files`
- 🙈 **Directive Comments**: Honors `# yamllint disable`, `enable`, `disable-line`, and `disable-file`
- 📋 **Four Report Formats**: `standard`, `parsable`, `github` annotations, and `json` with a `fixable` flag
- 🤖 **AI Agent Friendly**: JSON problems carry a `helpCommand` that points at the help for the rule
- 💡 **Built-in Help**: `yamllint help` serves a help card for each rule and topic, with runnable examples
- 🧩 **Embeddable Library**: Lints and fixes from your own .NET code, thread-safe and cancelable
- 📖 **API Reference**: Ships as Markdown inside the library package, for developers and coding agents
- ✅ **Self-Validation**: Built-in validation tests with TRX and JUnit output
- 🖥️ **Multi-Platform Support**: Builds and runs on Windows, Linux, macOS
- ⚙️ **Multi-Runtime Support**: The library targets .NET 10 and 11, and the tool targets .NET 10
- 🔁 **Comprehensive CI/CD**: GitHub Actions workflows for quality checks, builds, tests
- 🛡️ **Continuous Compliance**: CI generates evidence using [Continuous Compliance][link-continuous-compliance]

## Installation

Install the tool in a local tool manifest, the recommended way for a repository:

```bash
dotnet new tool-manifest
dotnet tool install DemaConsulting.YamlLint.Tool
```

Or install it globally, for CI or one machine:

```bash
dotnet tool install --global DemaConsulting.YamlLint.Tool
```

The examples in this README and the User Guide use the global command `yamllint`; with a local tool manifest, prefix it
with `dotnet`, as in `dotnet yamllint --version`. Python's yamllint uses the same command name, so prefer the local
manifest if both are installed. To embed YamlLint in an application, add the library instead:

```bash
dotnet add package DemaConsulting.YamlLint
```

## Getting Started

```bash
# Lint the YAML files under the current directory (a clean run prints nothing)
yamllint

# Lint specific files and folders
yamllint src/ config.yaml

# Fix what can be fixed, then report what remains
yamllint --fix .

# Preview the fixes as a unified diff, writing nothing (exit 1 if any file would change)
yamllint --fix --dry-run .

# Annotate a GitHub pull request, and fail on warnings too
yamllint -f github --strict .

# List the help topics, then read the card for one rule
yamllint help
yamllint help line-length
```

A minimal `.yamllint.yaml`:

```yaml
extends: default
ignore: |
  generated/
rules:
  line-length:
    max: 120
    level: warning
```

The exit code is `0` when there is no error, `1` for errors, and `2` for warnings only with `--strict`, so
`yamllint --strict .` works as a CI gate.

## Library Quick Start

Resolve the configuration the way the tool does, lint the files, and fix a string:

```csharp
using DemaConsulting.YamlLint.Configuration;
using DemaConsulting.YamlLint.Fixing;
using DemaConsulting.YamlLint.Linting;

// Find .yamllint.yaml like the tool does; configuration problems are returned, not thrown
var dir = Directory.GetCurrentDirectory();
var resolved = await SettingsResolver.ResolveAsync(dir);
if (!resolved.Succeeded)
{
    resolved.Diagnostics.ToList().ForEach(Console.Error.WriteLine);
    return 1;
}

// Lint files and folders; problems and unreadable files are reported in the result
var result = await YamlLinter.LintFilesAsync(new LintFilesRequest
{
    Settings = resolved.Settings!, Paths = ["src"], WorkingDirectory = dir, SettingsRoot = resolved.SettingsRoot
});
foreach (var problem in result.Problems)
{
    Console.WriteLine($"{problem.FilePath}:{problem.Line}:{problem.Column}: {problem.RuleId}: {problem.Message}");
}

foreach (var failure in result.Failures)
{
    Console.Error.WriteLine($"{failure.Path}: {failure.Message}");
}

// Fix a string without changing what the YAML loads to
Console.Write(YamlFixer.FixText("key:   value   \n", "app.yaml", resolved.Settings!).FixedText);
return result.ErrorCount > 0 || result.Failures.Count > 0 ? 1 : 0;
```

The API reference ships inside the package as Markdown, one small page at a time. Start at `api/api.md`.

## Learn More

The [User Guide][link-guide] covers everything else:

- [Installation][link-guide-installation]
- [Command-line options, report formats, and exit codes][link-guide-usage]
- [Configuration][link-guide-configuration]
- [The 23 rules][link-guide-rules]
- [Fixing files][link-guide-fixing]
- [Using the library][link-guide-library]
- [Using YamlLint with AI agents][link-guide-ai-agents]
- [Migrating from Python yamllint][link-guide-migrating]
- [Examples][link-guide-examples]
- [Continuous compliance and self-validation][link-guide-compliance]

## Self-Validation

Run the built-in validation tests, and optionally save the results as TRX or JUnit. The tests check the version and
help output, a clean file, a file with deliberate problems, a configuration file, and `--fix`, each in an isolated
temporary folder, so a passing run is evidence that the installed tool works:

```bash
yamllint --validate
yamllint --validate --results results.trx
```

## Documentation

Generated documentation includes:

- **Build Notes**: Release information and changes
- **User Guide**: Comprehensive usage documentation
- **Code Quality Report**: CodeQL and SonarCloud analysis results
- **Requirements**: Functional and non-functional requirements
- **Verification**: Requirement-to-test mapping and verification evidence design

## Contributing

See [CONTRIBUTING.md](https://github.com/demaconsulting/YamlLint/blob/main/CONTRIBUTING.md) for
guidelines on reporting bugs, suggesting features, and submitting pull requests.

## License

Copyright (c) DEMA Consulting. Licensed under the MIT License. See [LICENSE][link-license] for details.

By contributing to this project, you agree that your contributions will be licensed under the MIT License.

<!-- Badge References -->
[hero]: https://raw.githubusercontent.com/demaconsulting/YamlLint/main/docs/images/hero.png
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
[link-continuous-compliance]: https://github.com/demaconsulting/ContinuousCompliance
[link-guide]: https://github.com/demaconsulting/YamlLint/blob/main/docs/user_guide/introduction.md
[link-guide-installation]: https://github.com/demaconsulting/YamlLint/blob/main/docs/user_guide/installation.md
[link-guide-usage]: https://github.com/demaconsulting/YamlLint/blob/main/docs/user_guide/usage.md
[link-guide-configuration]: https://github.com/demaconsulting/YamlLint/blob/main/docs/user_guide/configuration.md
[link-guide-rules]: https://github.com/demaconsulting/YamlLint/blob/main/docs/user_guide/rules.md
[link-guide-fixing]: https://github.com/demaconsulting/YamlLint/blob/main/docs/user_guide/fixing.md
[link-guide-library]: https://github.com/demaconsulting/YamlLint/blob/main/docs/user_guide/library.md
[link-guide-ai-agents]: https://github.com/demaconsulting/YamlLint/blob/main/docs/user_guide/ai-agents.md
[link-guide-migrating]: https://github.com/demaconsulting/YamlLint/blob/main/docs/user_guide/migrating-from-python-yamllint.md
[link-guide-examples]: https://github.com/demaconsulting/YamlLint/blob/main/docs/user_guide/examples.md
[link-guide-compliance]: https://github.com/demaconsulting/YamlLint/blob/main/docs/user_guide/continuous-compliance.md
