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
    - **PyYamlStrictness** — the text that PyYAML rejects and the YAML reader accepts, with the position and reason of
      PyYAML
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
    - **MappingKeyReader** — the shared reading of the mappings and keys of a document
    - **MappingEntryLayout** — the text that each entry of a mapping occupies, and the edits that reorder
      entries
    - **KeyDuplicatesRule** — the key-duplicates rule
    - **KeyOrderingRule** — the key-ordering rule
    - **AnchorsRule** — the anchors rule, with the map of anchors and aliases
    - **ScalarQuoting** — the decision whether a string needs quotes
    - **QuotedStringsRule** — the quoted-strings rule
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
- **CanvasNet** — diagram rendering tool run as a Pandoc filter
- **FileAssert** — document assertion tool
- **HelpCards** — built-in help library
- **LintMark** — Markdown lint and auto-fix tool
- **Pandoc** — Markdown-to-HTML conversion tool
- **ReqStream** — requirements traceability tool
- **ReviewMark** — file review enforcement tool
- **SarifMark** — SARIF report conversion tool
- **SbomMark** — package SBOM generation and checking tool
- **SonarMark** — SonarCloud quality report tool
- **SonarScanner** — SonarCloud analysis submission tool
- **SysML2Tools** — architecture model validation and diagram rendering tool
- **TestResults** — test result model and TRX and JUnit serializers
- **TextLint** — spell-checking tool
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
- The development tool `tools/YamlLint.Verify` and its tests are not software items of the system and have no
  verification document of their own. Its role is described below and in the system verification design.

### Verification against Python yamllint and of the fixer

YamlLint does not compare itself with Python yamllint, and does not check its own fixes, at run time. Both are
verified at development time by the corpus verifier `tools/YamlLint.Verify`, a non-shipping development tool that is
not part of the system, the package, or the review structure. It has two modes:

- **lint-diff** lints every file of a curated corpus with the library and with `python -m yamllint -f parsable`
  under the same configurations (the presets `default` and `relaxed`, and the repository `.yamllint.yaml`) and reports,
  for each rule the library checks, the problems both report, the problems only the library reports, and the
  problems only yamllint reports. Files that either side calls invalid YAML are bucketed separately, because the two
  parsers recover differently; a file that only one side calls invalid is a failure. Crashes and timeouts are
  failures. Known intended differences are listed with their reasons in `tools/YamlLint.Verify/suppressions.json`.
- **fix-check** fixes every file in memory (nothing is ever written to an input) and checks that the loaded data is
  unchanged, in the YamlDotNet event model with YAML 1.1 scalar resolution, in the same model with the YAML 1.2 core
  schema, and by loading both texts with Python PyYAML; that the words of the comments are unchanged; that a second fix
  changes nothing; and that the fixed text lints clean. With `--unsafe-fixes` the unsafe fixes also run, and the data is
  compared under YAML 1.1 (and PyYAML) only, because those fixes change the YAML 1.2 reading on purpose. The problems
  that remain by design, those of the report-only rule `key-duplicates` and those of the unsafe rules while the unsafe
  fixes are off, are reported as the informational finding `not-fixed-by-design` and are not a failure. Invalid YAML is
  only checked for crashes. The fixer is reached through one adapter,
  `YamlFixerAdapter`, which is the single place to update when the fix engine changes.

The corpus is fetched by `tools/YamlLint.Verify/fetch-corpus.ps1` from the manifest `corpus-sources.json` into the
git-ignored folder `.corpus`, with a cap per source and the commit SHA of every source recorded: the YAML test suite and
the YAML 1.2 specification examples, real-world YAML of the major ecosystems (GitHub Actions, Kubernetes, Docker
Compose, Ansible, OpenAPI, CloudFormation, Helm, Argo, tool configuration), and the DEMA Consulting repositories, which
are verified in place with `--dema`. A run is started with
`dotnet run --project tools/YamlLint.Verify -- <lint-diff|fix-check> .corpus --dema`, writes a Markdown report with
`--report`, and exits with 0 when there is no unexpected difference. The verifier has its own tests
(`tools/YamlLint.Verify.Tests`) that run in CI with `dotnet test` and need neither network access nor Python. Its
results are interpreted as follows: any unexpected difference is a defect of the product (or a documented, deliberate
difference to be listed with its reason), never a reason to weaken a check.

## Folder Layout

The test folder structure mirrors the source subsystem breakdown:

```text
test/
├── DemaConsulting.YamlLint.Tests/       — library system, subsystem, and unit tests
├── DemaConsulting.YamlLint.Tool.Tests/  — tool unit and integration tests
└── OtsSoftwareTests/                    — integration tests of the runtime OTS items
```

The development tool and its own tests are in `tools/YamlLint.Verify` and `tools/YamlLint.Verify.Tests`.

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
