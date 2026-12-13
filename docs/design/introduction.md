# Introduction

This document provides the detailed design for YamlLint, which is delivered as the
`DemaConsulting.YamlLint` .NET library and the `DemaConsulting.YamlLint.Tool` .NET command-line
tool, and lints and fixes YAML files using yamllint-compatible configuration. It covers local
software items (systems, subsystems, and units) and the OTS software items they consume.

## Purpose

The purpose of this document is to describe the internal design of each software unit that
comprises YamlLint. It captures data models, algorithms, key methods, and
inter-unit interactions at a level of detail sufficient for formal code review, compliance
verification, and future maintenance. A reviewer should be able to understand how each item
satisfies its requirements without reading source code. The document does not restate
requirements; it explains how they are realized.

## Scope

Local items:

- **YamlLint**: system, subsystem, and unit design for the `DemaConsulting.YamlLint` library. The
  library has the `Configuration`, `FileSelection`, `Linting`, `Rules`, and `Fixing` subsystems.
- **YamlLintTool**: system, subsystem, and unit design for all local components of the
  command-line tool.

OTS items:

- **ApiMark**: integration and usage design.
- **BuildMark**: integration and usage design.
- **CanvasNet**: integration and usage design.
- **FileAssert**: integration and usage design.
- **HelpCards**: integration and usage design.
- **LintMark**: integration and usage design.
- **Pandoc**: integration and usage design.
- **ReqStream**: integration and usage design.
- **ReviewMark**: integration and usage design.
- **SarifMark**: integration and usage design.
- **SbomMark**: integration and usage design.
- **SonarMark**: integration and usage design.
- **SonarScanner**: integration and usage design.
- **SysML2Tools**: integration and usage design.
- **TestResults**: integration and usage design.
- **TextLint**: integration and usage design.
- **VersionMark**: integration and usage design.
- **WeasyPrint**: integration and usage design.
- **xUnit**: integration and usage design.
- **YamlDotNet**: integration and usage design.

The following topics are out of scope:

- Design documents are not produced for the test projects or build pipeline CI configuration
- The internal design of OTS software items is excluded; only integration and usage design is documented
- The development tool `tools/YamlLint.Verify` and its test project. It is not part of the shipped system and is not a
  software item: it has no requirements, design, or review set of its own.

Verification tooling: the correctness of the linter against Python yamllint and of the fixer is verified at
development time, not by run-time checks. The shipped tool contains no run-time comparison, proof, or re-check step.
The corpus verifier `tools/YamlLint.Verify` is a non-shipping development tool: in `lint-diff` mode it runs the
library and Python yamllint over a corpus of YAML files with the same configurations and reports, per rule, where they
agree and disagree; in `fix-check` mode it fixes every file in memory and checks that the loaded data (under YAML 1.1
and YAML 1.2, and with PyYAML) and the comments
are unchanged, that a second fix changes nothing, and that the result lints clean; with `--unsafe-fixes` it checks the
YAML 1.1 data and PyYAML only, and it reports the problems that are left by design (a repeated key, and the problems of
the unsafe rules while the unsafe fixes are off) as informational findings, not as failures. It is described in the
verification
documents, and its own tests run in the normal test pipeline.

## Software Structure

The software structure is modeled in SysML2 under `docs/sysml2/` and rendered to the diagram below by SysML2Tools as
part of the build pipeline. AI agents should query the SysML2 model directly (see the `sysml2tools-query` skill) rather
than parsing this diagram or the prose elsewhere in this document. The system captures the shipped runtime composition
only: its subsystems, units, and the runtime OTS libraries, HelpCards, TestResults, and YamlDotNet
(`docs/sysml2/model/ots.sysml`). The other OTS items listed in Scope above are OTS tools that never ship; they are parts
of the `Toolchain` in `docs/sysml2/model/tools.sysml`, drawn in *OTS Software Integration Design*.

![Software Structure](SoftwareStructureView.svg)

### Layering

The two systems form a strict two-layer architecture, and every later change must preserve it:

- **YamlLint (library)** owns **all linting and fixing logic**: configuration loading, file
  discovery, YAML parsing, the lint rules, the fixes, and results. It is usable by any .NET
  application and never depends on the tool.
- **YamlLintTool (command-line tool)** is a **thin front-end only**: argument parsing,
  console and log output, exit codes, self-validation, and calling the library. It contains no
  linting or fixing logic. The tool depends on the library, as shown by the dependency in the
  SysML2 model; the dependency never runs in the other direction.

New linting or fixing capability is therefore added to the library as subsystems and units with
their own requirements, design, and verification, and the tool only gains the command-line options
and output needed to invoke it.

The diagram below complements the structure view by showing how data flows at run time. The
`yamllint` entry point hands the paths and options to the thin `Cli` front-end, which calls the
library; inside the library the `Fixing` engine repairs the problems that have a fix, using the problems and the fixes
that the `Linting` engine finds, and `Linting` reads the YAML files, parses them with YamlDotNet,
and runs the rules, using the settings that `Configuration` loads from `.yamllint.yaml` and the
files that `FileSelection` picks with `yaml-files` and the ignore patterns. The problems return to
the tool, whose problem formatter writes them in the chosen format and sets the exit code.

![Run-time data flow: the yamllint entry point and Cli call the library, where Fixing repairs what Linting finds,
and Linting uses Configuration, FileSelection, Rules, and YamlDotNet to turn YAML files and .yamllint.yaml settings
into problems that the tool reports and turns into an exit code](architecture.svg)

## Folder Layout

- **src/** - source files and projects
  - **DemaConsulting.YamlLint/** - library source
    - **Configuration/** - settings model, configuration loader, and configuration file search
    - **FileSelection/** - gitignore-style pattern matcher and the selection of the files to lint
    - **Linting/** - the linting engine: entry points, document checking, syntax check, directives, and decoding
    - **Rules/** - lint rule contract and catalog, rule options, the line and token views of a document, and the
      contract and helpers for the fixes of the rules
    - **Fixing/** - the fixing engine: entry points, the fixing loop, the application of edits, the check that the data
      is unchanged, and the diff of a dry run
  - **DemaConsulting.YamlLint.Tool/** - main application source
    - **Cli/** - command-line interface subsystem, including `HelpCommand.cs` for the built-in help,
      `LintCommand.cs` for the lint command, `FixCommand.cs` for the fix command, and `ProblemFormatter.cs`
      for the output formats
    - **Help/** - built-in help cards (Markdown with front matter), embedded in the assembly
    - **SelfTest/** - self-validation subsystem
    - **Utilities/** - shared utilities subsystem
- **test/** - test projects
  - **DemaConsulting.YamlLint.Tests/** - tests of the library: system-level tests in `YamlLintTests.cs` and
    one folder per subsystem (`Configuration/`, `FileSelection/`, `Linting/`, `Rules/`, `Fixing/`)
  - **DemaConsulting.YamlLint.Tool.Tests/** - tests of the tool: `IntegrationTests.cs` and one folder per
    subsystem (`Cli/`, `SelfTest/`, `Utilities/`)
  - **OtsSoftwareTests/** - integration tests of the runtime OTS items, one test file per item
  - Each library and tool test project has a `TestSupport/` folder with its shared test helpers
- **tools/** - non-shipping development tools (`YamlLint.Verify` and its tests); not software items

## Document Conventions

Throughout this document:

- Class names, method names, property names, and file names appear in `monospace` font.
- The word **shall** denotes a design constraint that the implementation must satisfy.
- Section headings within each unit chapter follow a consistent structure: overview, data model,
  methods/algorithms, and interactions with other units.
- Text tables are used in preference to diagrams, which may not render in all PDF viewers.

## Companion Artifact Structure

Local software items have corresponding artifacts in parallel directory trees:

- Requirements: `docs/reqstream/{system}/.../{item}.yaml` (kebab-case)
- Design docs: `docs/design/{system}/.../{item}.md` (kebab-case)
- Verification design: `docs/verification/{system}/.../{item}.md` (kebab-case)
- Source code: `src/{System}/.../{Item}.cs` (PascalCase for C#)
- Tests: `test/{System}.Tests/.../{Item}Tests.cs` (PascalCase for C#)

OTS items have integration/usage design documentation parallel to system folders:

- Requirements: `docs/reqstream/ots/{ots-name}.yaml`
- Design: `docs/design/ots/{ots-name}.md`
- Verification: `docs/verification/ots/{ots-name}.md`
- Tests of runtime OTS items: `test/OtsSoftwareTests/{OtsName}Tests.cs`
- OTS tools use the same paths under an `ots/tools/` subfolder

Review-sets: defined in `.reviewmark.yaml`

## References

- yamllint documentation, the behavior and the configuration format that YamlLint is compatible with
  (<https://yamllint.readthedocs.io/>)
- YAML Ain't Markup Language (YAML) Version 1.2.2, the language that YamlLint checks
  (<https://yaml.org/spec/1.2.2/>)
