# YamlLint

![YamlLint Structure](YamlLintView.svg)

## Architecture

YamlLint is the `DemaConsulting.YamlLint` .NET class library. It is the reusable core of the
YamlLint product: the `yamllint` command-line tool (see the *YamlLintTool* design) consumes it,
and any other .NET application may reference it directly.

The library is built up subsystem by subsystem. It currently contains the `Rules` subsystem (the lint rule
contract and catalog, the typed rule options, and the line view of a document that the line-based rules
check), the `FileSelection` subsystem (the gitignore-style pattern matcher and the selection of the files
to lint), and the `Configuration` subsystem (the yamllint-format configuration loader with the built-in
`default` and `relaxed` configurations, the search for the configuration file, and the immutable settings
model); the linting engine is added in a later change. Its public API is correspondingly small:
`RuleCatalog`, `OptionValue`, and `OptionKind` for the rules, `IgnorePatternSet`, `FileSelector`, and their
request and result records for file selection, and `YamlLintSettings`, `RuleSettings`, `RuleLevel`,
`SettingsLoader`, `SettingsLocator`, `SettingsLoadResult`, and `SettingsDiagnostic` for configuration.

**Layering.** The library owns **all linting and fixing logic**: loading of the yamllint-compatible
`.yamllint.yaml` configuration, file discovery, YAML parsing, the lint rules, the fixes, and the
results. Each of these is added in later changes as a subsystem of this system with its own
requirements, design, and verification documents. The library is self-contained: it never depends
on the tool, so any .NET application can lint and fix YAML without it. The command-line tool is
only a thin front-end over this library and is not permitted to carry linting or fixing logic of
its own.

## External Interfaces

**NuGet Package**: The distribution interface for consumers.

- *Type*: NuGet package.
- *Role*: Provider.
- *Contract*: The package is named `DemaConsulting.YamlLint`, carries the README, icon, MIT license
  expression, and source-link metadata, and ships `net10.0` and `net11.0` assemblies with XML
  documentation and a symbols package.
- *Constraints*: The package contains no native assets. Its only runtime package dependency is
  YamlDotNet (see *Dependencies*).

**Public API**: The programmatic interface for consuming applications.

- *Type*: .NET assembly.
- *Role*: Provider.
- *Contract*: `RuleCatalog` (the rule names that yamllint defines and the ones this version implements),
  `OptionValue` (the typed value of a rule option), and `OptionKind`; `IgnorePatternSet` (the gitignore-style
  matcher) and `FileSelector` with `FileSelectionRequest`, `FileSelectionResult`, `SelectedFile`, and
  `FileFailure` (the selection of the files to lint); `YamlLintSettings`, `RuleSettings`, and `RuleLevel` (the
  settings model with the built-in `Default` and `Relaxed` configurations), `SettingsLoader` with
  `SettingsLoadResult` and `SettingsDiagnostic` (loading a yamllint-format configuration), and `SettingsLocator`
  (finding the configuration file). All other types are internal.
- *Constraints*: Every public type added later must be trim and AOT safe, so that applications
  can be published with trimming or Native AOT.

## Dependencies

- **Runtime**: YamlDotNet (OTS), the YAML parser and node model that the library uses for the
  configuration loader, syntax checking, and directive comments (see *ots/yamldotnet.md*).
- **Build time**: SourceLink and the SBOM targets package (both private to the build), and the
  .NET and Sonar analyzers. None of these flow to consumers of the package.
- **Consumers**: the `DemaConsulting.YamlLint.Tool` project depends on this library, never the
  reverse. The tool currently uses none of its types; the reference establishes the dependency
  direction that later changes build on.

## Risk Control Measures

N/A - not a safety-classified software item.

## Data Flow

N/A - the library exposes no end-to-end linting operation yet, so there is no input-to-output data flow to
describe; it is described when the linting engine is added.

## Design Constraints

- Platform: multi-targets net10.0 and net11.0; the platform requirements apply on Windows, Linux,
  and macOS.
- Trimming and Native AOT: the library must stay trim and AOT safe. It enables the trim, AOT, and
  single-file analyzers (`IsAotCompatible`) with warnings treated as errors, so reflection-dependent
  or otherwise AOT-unsafe code cannot be added without failing the build. The assembly is marked
  trimmable. This is a design constraint rather than a requirement: no Native AOT consumer is
  published or run in this release.
- Packaging: the library and the tool are packed and published as separate NuGet packages from the
  same repository and version.
- Dependencies: runtime dependencies must be kept minimal, so that the library stays small and
  trim and AOT safe for its consumers.
- Layering: all linting and fixing logic belongs in this library. The library must not reference
  the tool, and must not depend on console output, command-line parsing, or process exit codes,
  which are the tool's concerns.
