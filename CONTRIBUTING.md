# Contributing to YamlLint

Thank you for your interest in contributing to YamlLint! We welcome contributions from the community and
appreciate your help in making this project better.

## Code of Conduct

This project adheres to a [Code of Conduct][code-of-conduct]. By participating, you are expected to uphold this code.
Please report unacceptable behavior through GitHub.

## How to Contribute

### Reporting Bugs

If you find a bug, please create an issue on GitHub with the following information:

- **Description**: Clear description of the bug
- **Steps to Reproduce**: Detailed steps to reproduce the issue
- **Expected Behavior**: What you expected to happen
- **Actual Behavior**: What actually happened
- **Environment**: Operating system, .NET version, YamlLint Tool version
- **Logs**: Any relevant error messages or logs

### Suggesting Features

We welcome feature suggestions! Please create an issue on GitHub with:

- **Feature Description**: Clear description of the proposed feature
- **Use Case**: Why this feature would be useful
- **Proposed Solution**: Your ideas on how to implement it (optional)
- **Alternatives**: Any alternative solutions you've considered (optional)

### Submitting Pull Requests

We follow a standard GitHub workflow for contributions:

1. **Fork** the repository
2. **Clone** your fork locally
3. **Create a branch** for your changes (`git checkout -b feature/my-feature`)
4. **Make your changes** following our coding standards
5. **Test your changes** thoroughly
6. **Commit your changes** with clear commit messages
7. **Push** to your fork
8. **Create a Pull Request** to the main repository

## Development Setup

### Prerequisites

- [.NET SDK][dotnet-download] 10.0 and 11.0 (both are required: the 11.0 SDK builds the
  `net11.0` target and the .NET 10 runtime runs the `net10.0` tests)
- Git
- A code editor (Visual Studio, VS Code, or Rider recommended)

### Getting Started

1. Clone the repository:

   ```bash
   git clone https://github.com/demaconsulting/YamlLint.git
   cd YamlLint
   ```

2. Restore dependencies:

   ```bash
   dotnet tool restore
   dotnet restore
   ```

3. Build the project:

   ```bash
   dotnet build --configuration Release
   ```

4. Run unit tests:

   ```bash
   dotnet test --configuration Release
   ```

## Coding Standards

### General Guidelines

- Follow the [C# Coding Conventions][csharp-conventions]
- Use clear, descriptive names for variables, methods, and classes
- Write XML documentation comments for all public, internal, and private members
- Keep methods focused and single-purpose
- Write tests for new functionality

### Code Style

This project enforces code style through `.editorconfig`. Key requirements:

- **Indentation**: 4 spaces for C#, 2 spaces for YAML/JSON/XML
- **Line Endings**: LF (Unix-style)
- **Encoding**: UTF-8
- **Namespaces**: Use file-scoped namespace declarations
- **Braces**: Required for all control statements
- **Naming Conventions**:
  - Interfaces: `IInterfaceName`
  - Classes/Structs/Enums: `PascalCase`
  - Methods/Properties: `PascalCase`
  - Parameters/Local Variables: `camelCase`

### XML Documentation

All members require XML documentation with proper indentation:

```csharp
/// <summary>
///     Brief description of what this does.
/// </summary>
/// <param name="parameter">Description of the parameter.</param>
/// <returns>Description of the return value.</returns>
public int ExampleMethod(string parameter)
{
    // Implementation
}
```

Note the spaces after `///` for proper indentation in summary blocks.

## Testing Guidelines

### Test Framework

We use MSTest v4 for unit and integration tests.

### Test Naming Convention

Use the pattern: `ClassName_MethodUnderTest_Scenario_ExpectedBehavior`

Examples:

- `Program_Main_NoArguments_ReturnsSuccess`
- `Context_Create_WithInvalidFlag_ThrowsArgumentException`
- `Validation_Run_AllTests_ReturnsSuccess`

### Writing Tests

- Write tests that are clear and focused
- Use modern MSTest v4 assertions:
  - `Assert.HasCount(expectedCount, collection)`
  - `Assert.IsEmpty(collection)`
  - `Assert.DoesNotContain(item, collection)`
- Always clean up resources (use `try/finally` for console redirection)
- Link tests to requirements in `requirements.yaml` when applicable

### Running Tests

#### Unit Tests

```bash
# Run all unit tests
dotnet test --configuration Release

# Run specific unit test
dotnet test --filter "FullyQualifiedName~YourTestName"

# Run with coverage
dotnet test --collect "XPlat Code Coverage"
```

#### Self-Validation Tests

```bash
# Run self-validation tests
dotnet run --project src/DemaConsulting.YamlLint.Tool \
  --configuration Release --framework net10.0 --no-build -- --validate
```

#### Corpus Verification (development only)

`tools/YamlLint.Verify` compares the library with Python yamllint and checks the fixer over a corpus of real YAML. It
is a development tool, not part of the shipped package, and needs `git` and `python` with `yamllint` and `PyYAML`
installed (for example `pip install yamllint PyYAML`; the repository's own lint and fix scripts do not use Python).

```pwsh
# Fetch the corpus into .corpus (git-ignored, never committed; shallow, capped, commit SHAs recorded)
pwsh tools/YamlLint.Verify/fetch-corpus.ps1

# lint-diff: per-rule agreement with Python yamllint for the default, relaxed and repository configurations
dotnet run --project tools/YamlLint.Verify -- lint-diff .corpus --dema --report artifacts/lint-diff.md

# fix-check: data, comments, idempotency and lint-clean checks of the fixer (the library fixer is reached
# through tools/YamlLint.Verify/FixCheck/YamlFixerAdapter.cs; --fixer identity tests the checks alone)
dotnet run --project tools/YamlLint.Verify -- fix-check .corpus --dema --report artifacts/fix-check.md

# fix-check with the unsafe fixes (truthy, octal-values, float-values, key-ordering): YAML 1.1 and PyYAML data only
dotnet run --project tools/YamlLint.Verify -- fix-check .corpus --dema --unsafe-fixes --report artifacts/fix-check-unsafe.md
```

Useful options are `--config <default|relaxed|repo|file>` (repeatable), `--only <text>`, `--max-files <n>`,
`--jobs <n>`, `--python <path>` and `--suppressions <file>` (known intended differences with a reason each). The exit
code is 0 when there is no unexpected difference, 1 otherwise and 2 for a setup error; `--help` lists everything. Its
own tests run with the normal `dotnet test` and do not need Python or the corpus.

## Documentation

### Markdown Guidelines

All markdown files must follow these rules (enforced by LintMark):

- Maximum line length: 120 characters
- Use ATX-style headers (`# Header`)
- Lists must be surrounded by blank lines
- Use reference-style links: `[text][ref]` with `[ref]: url` at document end
- **Exceptions**:
  - `README.md` uses absolute URLs (it's included in the NuGet package)
  - AI agent markdown files (`.github/agents/*.agent.md`) use inline links
    `[text](url)` so URLs are visible in agent context

### Spell Checking

All files are spell-checked using TextLint. **Never** add a word to the `.textlint.yaml` word list in order to silence a
spell-checking failure. Doing so defeats the purpose of spell-checking and reduces the quality of the repository.

- If TextLint flags a word that is **misspelled**, fix the spelling in the source file.
- If TextLint flags a word that is a **genuine technical term** (tool name, project identifier, etc.) and is spelled
  correctly, raise a **proposal** (e.g. comment in a pull request) explaining why the word should be added. The
  proposal must be reviewed and approved before the word is added to the list.

### Help Cards

The built-in help (`yamllint help`) is served from Markdown help cards in
`src/DemaConsulting.YamlLint.Tool/Help/`, which the DemaConsulting.HelpCards package embeds in the tool
assembly. `Cli/HelpCommand.cs` is the only code that uses the package.

- **One file per topic.** The path below `Help/`, without `.md`, is the card id. `_source.md` names the source
  (`name:`) and sets `schema: 2`.
- **Front matter.** Every card has a `title`, a `summary` (at most 80 characters for a topic, 100 otherwise), and
  at least one purpose tag: `tutorial`, `reference`, or `troubleshooting`. The cards of lint rules and of the
  `syntax` problem also carry the tag `rule`. Add `aliases` for topic names that users commonly guess, such as
  `examples`, so `help <name>` finds the card.
- **New topics.** Add the id of every new top-level card to `HelpCommand.RootCardIds`, the one list of topics; a
  missing or extra topic fails the tests.
- **New rules.** A rule that the library starts to check needs a root card named exactly like the rule, with the
  tag `rule` and the skeleton of the other rule cards: what it checks, then the sections `## Reported as` (message,
  column, failing YAML), `## How to fix` (opening with the line `Fixable: WORD.`, then numbered steps with the corrected
  YAML), `## Options` (one `- name: meaning. Default ...` item per option), and `## Details` when needed. Add the id to
  `RootCardIds`, add the item of the rule to the list in the `rules` card, and give the card command examples that fail
  and pass. The tests compare `RuleCatalog` with the cards, so a missing card or item fails the build.
- **Examples.** Give every task a runnable `command` example, one command per example: no pipes, redirection, or
  `&&`. Wrap `content` in single quotes and use double quotes inside the command, which bash, PowerShell, and cmd
  read alike. State the result when it matters with `exit:` (default 0) and `expect:`, a short fragment that must
  appear somewhere in the console output; `expect` cannot check a file that the command writes. Keep each
  `description` to one short line.
- **Getting started.** Say how to install the tool for CI: the .NET version it needs (from `TargetFrameworks`), a
  local tool manifest, and the global install as the alternative. The CI example must be a complete GitHub Actions
  steps snippet (`language: yaml`) with `actions/setup-dotnet` for that .NET version, `dotnet tool restore`, and a
  `dotnet <command>` step that runs the tool's main function; prose alone is not enough. Mark the install and CI
  examples as `snippet` examples so that the example runner does not run them.
- **Input files.** Show complete files only for formats that users author, and describe formats that the tool produces
  (TRX, JUnit) in prose. When an example reads a file that users do not author (for example a SARIF file from an
  analyzer), keep it in the test project under `TestData/HelpExamples/`, copy it to the test output with
  `<None Update=…>` (not a second `Include`), and copy it into `invocation.WorkingDirectory` in the example-runner test
  before running the tool. `save-as` names must start with a letter or digit and cannot end in `.md` (HelpCards 0.1.0),
  so it cannot write dotfiles or `.md` names: stage such files from `TestData` or use `.markdown`. Check that
  `.gitignore` does not hide staged files. Generate binary inputs in the test or link them from `src`. Examples that
  need a network, a server, or credentials are `kind: snippet` with `save-as`. A file that the runner cannot save, such
  as YAML without a final line feed, is written by `TestSupport/HelpExampleFixtures.cs` for the commands that name it; a
  file with trailing spaces is a `file:` data file next to the card. Never check bad YAML in as a `.yaml` file: the
  repository lints them all.
- **Write for the terminal.** Follow *Write for the Terminal* in the HelpCards user guide
  (`docs/user_guide/writing-cards.md`): no tables (write lists as `- TERM: description` on one logical line), backticks
  only where code must be told apart from prose, no bold lead-ins, the real command in a short fenced `shell` block,
  links written without backticks and only as parenthetical references ("(more in [[fixing]])"), what the topic does
  first, and upper-case placeholders (`FILE`, `N`), not `<file>`. A walkthrough that installs a local tool writes every
  later command as `dotnet yamllint`, or says once that other topics show the global form.
- **Width.** Text output re-wraps paragraphs and list items after links are expanded, so do not wrap by hand around
  links. At `--width 80` no line outside a fenced block may be wider than 80 characters, and no printed line may be
  wider than 120; long messages or commands belong in a fenced `text` or `shell` block.
- **Text.** Cards are linted and spell-checked like any Markdown file: no body line starting with `#` other than a
  `##` section heading (never `## Examples`, `## See also`, or `## Cards`, which HelpCards generates), and every
  fenced block names its language. A GitHub Actions step in an example never puts `${{ }}` inside `run:`: pass the
  value through `env:` and read it as `"$VAR"` with `shell: bash`.

Run `pwsh ./build.ps1 -Changed` after changing a card. The `HelpCommand` unit tests validate every card, with
warnings treated as errors, and check its printed width; an integration test runs every command example against
the built tool and compares the result with the card.

## Quality Checks

Before submitting a pull request, ensure all quality checks pass.

While developing, the scripts can limit themselves to what your change affects (compared with `origin/main`,
including uncommitted files). Each script requires a scope and prints its usage with `-Help`; run the full
`-All` checks below before submitting:

```pwsh
pwsh ./build.ps1 -Changed    # build and test only the test projects the changes affect
pwsh ./fix.ps1 -Changed      # auto-fix only the changed file types
pwsh ./lint.ps1 -Changed     # run only the lint checks whose inputs changed
```

### 1. Build and Test

```bash
# Build the project
dotnet build --configuration Release

# Run unit tests
dotnet test --configuration Release
```

All tests must pass with zero warnings. The script equivalent is `pwsh ./build.ps1 -All`.

### 2. Linting

```pwsh
# After making changes: applies dotnet format, markdown, and YAML fixes silently
pwsh ./fix.ps1 -All

# Before submitting a pull request: all linters must pass
pwsh ./lint.ps1 -All
```

### 3. Code Coverage

Maintain or improve code coverage. Use the `--collect "XPlat Code Coverage"` option when running tests.

## Commit Messages

Write clear, concise commit messages:

- Use present tense ("Add feature" not "Added feature")
- Use imperative mood ("Move cursor to..." not "Moves cursor to...")
- Limit first line to 72 characters
- Reference issues and pull requests when applicable

Examples:

- `Add support for custom report headers`
- `Fix crash when results file path is invalid`
- `Update documentation for --report-depth option`
- `Refactor argument parsing for better testability`

## Pull Request Process

1. **Update Documentation**: Update relevant documentation for your changes
2. **Add Tests**: Include tests that cover your changes
3. **Run Quality Checks**: Ensure all linters, tests, and builds pass
4. **Submit PR**: Create a pull request with a clear description
5. **Code Review**: Address feedback from maintainers
6. **Merge**: Once approved, a maintainer will merge your PR

### Pull Request Template

When creating a pull request, include:

- **Description**: What changes does this PR introduce?
- **Motivation**: Why are these changes needed?
- **Related Issues**: Link to any related issues
- **Testing**: How have you tested these changes?
- **Checklist**:
  - [ ] Tests added/updated
  - [ ] Documentation updated
  - [ ] All tests pass
  - [ ] Code follows style guidelines
  - [ ] No new warnings introduced

## Requirements Management

YamlLint uses [DemaConsulting.ReqStream][reqstream] for requirements traceability:

- All requirements are defined in `requirements.yaml`
- Each requirement should be linked to test cases
- Run `dotnet reqstream` to generate requirements documentation
- Use the `--enforce` flag to ensure all requirements have test coverage

## Release Process

Releases are managed by project maintainers. The process includes:

1. Version bump in project files
2. Tag the release in Git
3. Build and test across all supported platforms
4. Publish NuGet package
5. Create GitHub release with artifacts and release notes

## Getting Help

- **Questions**: Use [GitHub Discussions][discussions]
- **Bugs**: Report via [GitHub Issues][issues]
- **Security**: See [SECURITY.md][security] for vulnerability reporting

## License

By contributing to YamlLint, you agree that your contributions will be licensed under the MIT License.

Thank you for contributing to YamlLint!

[code-of-conduct]: https://github.com/demaconsulting/YamlLint/blob/main/CODE_OF_CONDUCT.md
[dotnet-download]: https://dotnet.microsoft.com/download
[csharp-conventions]: https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions
[reqstream]: https://github.com/demaconsulting/ReqStream
[discussions]: https://github.com/demaconsulting/YamlLint/discussions
[issues]: https://github.com/demaconsulting/YamlLint/issues
[security]: https://github.com/demaconsulting/YamlLint/blob/main/SECURITY.md
