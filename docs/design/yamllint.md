# YamlLint

![YamlLint Structure](YamlLintView.svg)

## Architecture

YamlLint is the `DemaConsulting.YamlLint` .NET class library. It is the reusable core of the
YamlLint product: the `yamllint` command-line tool (see the *YamlLintTool* design) consumes it,
and any other .NET application may reference it directly.

The library is built from four subsystems:

- **Rules**: the lint rule contract and catalog, the typed rule options, the line view of a document, and one unit
  for each implemented rule (`trailing-spaces`, `line-length`, `new-line-at-end-of-file`, `new-lines`, and
  `empty-lines`).
- **FileSelection**: the gitignore-style pattern matcher and the selection of the files to lint from the paths that
  a user names.
- **Configuration**: the yamllint-format configuration loader with the built-in `default` and `relaxed`
  configurations, the search for the configuration file, and the immutable settings model.
- **Linting**: the engine. It reads and decodes files, reports YAML syntax errors, runs the rules that the settings
  enable, honors the `# yamllint` directive comments, the levels, and the per-rule ignore patterns, and returns the
  problems of all files in a deterministic order.

```mermaid
flowchart TD
    Linting --> Configuration
    Linting --> FileSelection
    Linting --> Rules
    Configuration --> Rules
    Configuration --> FileSelection
```

`Rules` and `FileSelection` are leaves. `Configuration` uses the rule catalog to validate rule names and options and
the ignore pattern set for the ignore lists. `Linting` combines the other three behind the two entry points of the
library. Fixing, the second half of the product, is added later as a further subsystem.

**Layering.** The library owns **all linting and fixing logic**: loading of the yamllint-compatible
`.yamllint.yaml` configuration, file discovery, YAML parsing, the lint rules, the fixes, and the results. The
library is self-contained: it never depends on the tool, so any .NET application can lint YAML without it. The
command-line tool is only a thin front-end over this library and is not permitted to carry linting or fixing logic
of its own.

## External Interfaces

**NuGet Package**: The distribution interface for consumers.

- *Type*: NuGet package.
- *Role*: Provider.
- *Contract*: The package is named `DemaConsulting.YamlLint`, carries the README, icon, MIT license
  expression, and source-link metadata, and ships `net10.0` and `net11.0` assemblies with XML
  documentation and a symbols package.
- *Constraints*: The package contains no native assets. Its only runtime package dependency is
  YamlDotNet (see *Dependencies*).

**Linting API**: The programmatic interface for linting.

- *Type*: .NET assembly, namespace `DemaConsulting.YamlLint.Linting`.
- *Role*: Provider.
- *Contract*: `YamlLinter.LintText(text, displayPath, settings)` lints a text, and
  `YamlLinter.LintFilesAsync(request, cancellationToken)` selects, reads, and lints files. Both return a
  `LintResult`: the `LintProblem` list (file, line, column, level, rule identifier, message) in a deterministic
  order, the files that could not be checked as `FileFailure` values, the number of files checked, and the counts of
  errors and warnings. A rule identifier is one of `RuleCatalog.ImplementedRuleIds` or `syntax`, the problem for YAML
  that does not parse.
- *Constraints*: Stateless and safe for concurrent use, also with shared settings. `LintText` is synchronous and
  not cancelable; `LintFilesAsync` observes its cancellation token before each file and while reading, and
  throws `OperationCanceledException`. Invalid rule options throw `ArgumentException` from the call.

**Configuration API**: The programmatic interface for settings.

- *Type*: .NET assembly, namespace `DemaConsulting.YamlLint.Configuration`.
- *Role*: Provider.
- *Contract*: `YamlLintSettings` (with the built-in `Default` and `Relaxed` configurations), `RuleSettings`, and
  `RuleLevel` form the immutable settings model, which is changed with `with` expressions, `WithRule`, and
  `WithRules`. `SettingsLoader` (`Parse`, `ParseConfigData`, `LoadFileAsync`) loads a yamllint-format configuration
  into a `SettingsLoadResult` that holds the settings or every `SettingsDiagnostic` with file, line, and column.
  `SettingsLocator` finds the configuration file that applies to a directory. `SettingsResolver.ResolveAsync`
  applies the precedence of the tool (an explicit file, else explicit data, else the nearest file, else the default
  settings) and returns a `SettingsResolveResult` with the settings, the root directory of their ignore patterns,
  and the diagnostics.
- *Constraints*: Immutable and safe for concurrent use; configuration errors are returned, never thrown.

**File Selection API**: The programmatic interface for choosing files.

- *Type*: .NET assembly, namespace `DemaConsulting.YamlLint.FileSelection`.
- *Role*: Provider.
- *Contract*: `IgnorePatternSet` is the gitignore-style matcher, and `FileSelector.Select` with
  `FileSelectionRequest`, `FileSelectionResult`, `SelectedFile`, and `FileFailure` selects the files to lint in a
  deterministic order.
- *Constraints*: Stateless and safe for concurrent use; `Select` observes its cancellation token.

**Rule API**: The description of the rules that exist.

- *Type*: .NET assembly, namespace `DemaConsulting.YamlLint.Rules`.
- *Role*: Provider.
- *Contract*: `RuleCatalog` lists the 23 rule names that yamllint defines and the ones this version implements, and
  `OptionValue` with `OptionKind` is the typed value of a rule option.
- *Constraints*: Immutable and safe for concurrent use. All other types of the library are internal.
  Every public type must be trim and AOT safe, so that applications can be published with trimming or Native AOT.

## Dependencies

- **Runtime**: YamlDotNet (OTS), the YAML parser, scanner, and node model that the library uses for the
  configuration loader, syntax checking, and directive comments (see *ots/yamldotnet.md*). No YamlDotNet type
  appears in the public API.
- **Build time**: SourceLink and the SBOM targets package (both private to the build), and the
  .NET and Sonar analyzers. None of these flow to consumers of the package.
- **Consumers**: the `DemaConsulting.YamlLint.Tool` project depends on this library, never the
  reverse.

## Risk Control Measures

N/A - not a safety-classified software item.

## Data Flow

The two entry points of the library share one flow, with the file steps only for `LintFilesAsync`:

1. The caller supplies settings (built in code, taken from a preset, or loaded by the `Configuration` subsystem
   from a configuration file or text) and either a text or the paths to lint.
2. The `Linting` subsystem creates the rules that the settings enable, through the rule catalog. Invalid options
   stop the run here with an `ArgumentException` that lists all of them.
3. For files, the `FileSelection` subsystem selects the files from the paths, the YAML file patterns, and the
   ignore patterns, and the engine reads and decodes each file; a path or file that cannot be used becomes a
   failure and the run goes on.
4. For each document, the engine reports a YAML syntax error, runs each configured rule on the lines of the
   document, drops the findings that the rule's ignore patterns and the directive comments disable, and gives
   each remaining finding the file, the level of the rule's settings, and the rule identifier.
5. The problems are ordered by line, column, and rule, and the result carries them, the failures, and the counts
   back to the caller, which decides how to show them and which exit status to use.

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
- Concurrency: the public API is stateless and the settings, requests, and results are immutable, so every public
  type is safe for concurrent use. Files are linted one after another so that results are deterministic.
- Adding a rule: a new rule is one class that implements the rule contract plus one entry in the rule catalog; the
  configuration loader, the engine, and the other rules do not change.
