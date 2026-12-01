# Introduction

This document provides the verification design for YamlLint, which is delivered as the
`DemaConsulting.YamlLint` .NET library and the `DemaConsulting.YamlLint.Tool` .NET command-line
tool, and lints and fixes YAML files using yamllint-compatible configuration.

## Purpose

The purpose of this document is to describe how each requirement for YamlLint is
verified. For every software item — system, subsystem, and unit — this document names the
verification approach, identifies the test scenarios (including boundary conditions and error
paths), describes what is mocked or stubbed, and maps each requirement to at least one named
test scenario. The document does not restate design; it explains how the design is proven correct.

## Scope

This document covers the verification design for the following software items:

**Local items:**

- **YamlLint** — system, subsystem, and unit verification for the `DemaConsulting.YamlLint` library:
  - **Configuration** subsystem
    - **SettingsModel** — immutable settings, built-in configurations, and the extends overlay
    - **SettingsLoader** — loading of yamllint-format configuration with positioned errors
    - **SettingsLocator** — search for the configuration file
    - **SettingsResolver** — choice of the configuration that applies to a run, with its settings root
  - **FileSelection** subsystem
    - **IgnorePatternSet** — gitignore-style pattern matcher
    - **FileSelector** — selection of the files to lint
  - **Linting** subsystem
    - **YamlLinter** — public entry points for linting a text and files, and the result types
    - **DocumentLinter** — checking of one document with the configured rules
    - **SyntaxChecker** — YAML syntax check with positions
    - **DirectiveMap** — `# yamllint` directive comments
    - **SourceReader** — decoding of file bytes into text
  - **Rules** subsystem
    - **RuleCatalog** — rule catalog, rule contract, and rule creation
    - **RuleOptions** — typed rule option values and the option reader
    - **SourceDocument** — line and terminator view of a document, and its token view on first use
    - **TokenStream** — tokens and comments of a document with exact positions
    - **TokenSpacing** — check of the spaces between two neighboring tokens
    - **TrailingSpacesRule** — the trailing-spaces rule
    - **NewLineAtEndOfFileRule** — the new-line-at-end-of-file rule
    - **NewLinesRule** — the new-lines rule
    - **LineLengthRule** — the line-length rule
    - **EmptyLinesRule** — the empty-lines rule
    - **DocumentStartRule** — the document-start rule
    - **DocumentEndRule** — the document-end rule
    - **ColonsRule** — the colons rule
    - **CommasRule** — the commas rule
    - **HyphensRule** — the hyphens rule
    - **IndentationRule** — the indentation rule
    - **FlowCollectionRule** — the shared check of flow collections for the braces and brackets rules
    - **BracesRule** — the braces rule
    - **BracketsRule** — the brackets rule
    - **CommentsRule** — the comments rule
    - **CommentsIndentationRule** — the comments-indentation rule
    - **PlainScalarScanner** — the plain scalars of a document with the context that the value rules share
    - **TruthyRule** — the truthy rule
    - **OctalValuesRule** — the octal-values rule
    - **FloatValuesRule** — the float-values rule
    - **EmptyValuesRule** — the empty-values rule
- **YamlLintTool** — system, subsystem, and unit verification:
  - **Program** — entry point and execution orchestrator
  - **Cli** subsystem
    - **Context** — argument parser and I/O owner
    - **HelpCommand** — built-in help command
    - **LintCommand** — lint command glue (configuration, library calls, exit codes)
    - **FixCommand** — fix command glue (library calls, report of the fixes, exit codes)
    - **ProblemFormatter** — standard, parsable, GitHub, and JSON output formats
  - **SelfTest** subsystem
    - **Validation** — self-validation test runner
  - **Utilities** subsystem
    - **PathHelpers** — safe path combination utilities

**OTS items:**

- **ApiMark** — API reference generation tool
- **BuildMark** — build-notes documentation tool
- **FileAssert** — document assertion tool
- **HelpCards** — built-in help library
- **Pandoc** — Markdown-to-HTML conversion tool
- **ReqStream** — requirements traceability tool
- **ReviewMark** — file review enforcement tool
- **SarifMark** — SARIF report conversion tool
- **SonarMark** — SonarCloud quality report tool
- **SysML2Tools** — architecture model validation and diagram rendering tool
- **TestResults** — test result model and TRX and JUnit serializers
- **VersionMark** — tool-version documentation tool
- **WeasyPrint** — HTML-to-PDF conversion tool
- **xUnit** — unit-testing framework
- **YamlDotNet** — YAML parser and node model

The following topics are out of scope:

- Verification documents are not produced for the test projects themselves — they are the
  means of verification, not subjects of it
- Build pipeline CI configuration is excluded
- The internal implementation of OTS software items is excluded; only integration and usage
  are verified

## Folder Layout

The test folder structure mirrors the source subsystem breakdown:

```text
test/
├── DemaConsulting.YamlLint.Tests/       — library system, subsystem, and unit tests
├── DemaConsulting.YamlLint.Tool.Tests/  — tool unit and integration tests
└── OtsSoftwareTests/                    — integration tests of the runtime OTS items
```

## Companion Artifact Structure

In-house items have corresponding artifacts in parallel directory trees:

- Requirements: `docs/reqstream/{system}/.../{item}.yaml` (kebab-case)
- Design docs: `docs/design/{system}/.../{item}.md` (kebab-case)
- Verification design: `docs/verification/{system}/.../{item}.md` (kebab-case)
- Source code: `src/{System}/.../{Item}.cs` (PascalCase for C#)
- Tests: `test/{System}.Tests/.../{Item}Tests.cs` (PascalCase for C#)

OTS items have parallel artifacts in:

- Requirements: `docs/reqstream/ots/{ots-name}.yaml` (kebab-case)
- Verification: `docs/verification/ots/{ots-name}.md` (kebab-case)
- Tests of runtime OTS items: `test/OtsSoftwareTests/{OtsName}Tests.cs` (PascalCase for C#)
- OTS tools use the same paths under an `ots/tools/` subfolder

Review-sets: defined in `.reviewmark.yaml`

## References

- YAML Ain't Markup Language (YAML) Version 1.2.2 (<https://yaml.org/spec/1.2.2/>)
- yamllint documentation (<https://yamllint.readthedocs.io/>)
