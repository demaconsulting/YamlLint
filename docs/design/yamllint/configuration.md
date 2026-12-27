## Configuration

![Configuration Structure](ConfigurationView.svg)

### Overview

The `Configuration` subsystem is the part of the YamlLint library that turns a yamllint-format configuration into
settings. It finds the configuration file that applies to a directory, loads it (including the files and built-in
configurations that it extends), reports every error together with the file, and the line and column where it is written
when it has a position, and offers the result as an immutable settings model that applications can also build in code.
The settings describe a lint run completely: the settings of each of the 23 rules that yamllint defines (whether the
rule runs, its level, its explicitly set options, and the paths it ignores), the paths that no rule checks, the patterns
that decide which files in a directory are YAML files, and the locale.

The subsystem contains four units: `SettingsModel` (the immutable model, the built-in `default` and `relaxed`
configurations, and the overlay that applies a configuration on top of the one it extends), `SettingsLoader` (the
reading of the configuration with SharpYaml, its validation, and its error reporting), `SettingsLocator` (the search
for the configuration file), and `SettingsResolver` (the choice of the configuration that applies to a run, with the
directory that its ignore patterns are relative to). The subsystem knows nothing about linting a document: it does not
run rules, it only checks that a configuration is valid by asking the rule catalog to validate the options of the rules.

### Interfaces

**SettingsLoader.Parse, ParseConfigData, LoadFileAsync**: The public loading of a configuration.

- *Type*: In-process .NET public static class (`SettingsLoader`) with the public result types
  `SettingsLoadResult` and `SettingsDiagnostic`.
- *Role*: Provider.
- *Contract*: `Parse(yaml, sourceName, baseDirectory)` loads configuration text; `ParseConfigData(data,
  baseDirectory)` loads the data of a `--config-data` option (a preset name or inline YAML);
  `LoadFileAsync(path, cancellationToken)` reads and loads a file. Each returns a `SettingsLoadResult` that holds
  either the settings or every error as a `SettingsDiagnostic` with message and file, and with line and column when
  the error has a position (an error without a position, such as a file that cannot be read, has a `null` line and
  column and prints as `file: error: message`); there is
  never both. A diagnostic with a position prints as `file(line,column): error: message`.
- *Constraints*: Stateless and safe for concurrent use. `Parse` and `ParseConfigData` are synchronous and not
  cancelable and read files only for `extends` with a file and `ignore-from-file`. `LoadFileAsync` observes the
  token before it reads the file and throws `OperationCanceledException`. Configuration errors are never thrown.

**YamlLintSettings, RuleSettings, RuleLevel**: The public settings model.

- *Type*: In-process .NET public sealed records and an enumeration.
- *Role*: Provider.
- *Contract*: `YamlLintSettings.Default` and `Relaxed` are the built-in configurations; the settings are changed
  with a `with` expression, `WithRule`, or `WithRules`, which return new settings. `GetRule(id)` and `Rules`
  give the `RuleSettings` of every rule. `RuleSettings.Enable(level, options)` and `Disable()` create rule
  settings.
- *Constraints*: Immutable: assigned collections are copied, and the collections that are returned (including the
  file patterns of the shared presets) are read-only wrappers that cannot be changed by casting. Safe for concurrent
  use. Methods that take a rule name throw `ArgumentException` for a name that yamllint does not define.

**SettingsLocator.Find, FileNames**: The public search for a configuration file.

- *Type*: In-process .NET public static class (`SettingsLocator`).
- *Role*: Provider.
- *Contract*: `Find(startDirectory)` returns the full path of the nearest configuration file, trying `.yamllint`,
  `.yamllint.yaml`, and `.yamllint.yml` in each directory from the start directory up to the file system root, or
  `null`. A relative start directory is resolved against the current directory. A `null` argument throws
  `ArgumentNullException` and an empty one `ArgumentException`; a path that is not valid, a directory that does not
  exist, and a search that finds nothing all return `null`.
- *Constraints*: Stateless and safe for concurrent use. Synchronous; only checks that files exist. `FileNames` is a
  read-only list that cannot be changed by casting.

**SettingsResolver.ResolveAsync**: The public choice of the configuration that applies to a run.

- *Type*: In-process .NET public static class (`SettingsResolver`) with the public result type
  `SettingsResolveResult`.
- *Role*: Provider.
- *Contract*: `ResolveAsync(workingDirectory, configFile, configData, cancellationToken)` uses the explicit file,
  else the explicit data, else the nearest configuration file found from the working directory, else the default
  settings. The `SettingsResolveResult` holds either the settings or every `SettingsDiagnostic`, and always the
  `SettingsRoot`: the full path of the directory that the ignore patterns are relative to (the directory of the
  configuration file, else the working directory), which is the `SettingsRoot` of a lint request.
- *Constraints*: Stateless and safe for concurrent use. Reads files only through the loader and the locator.
  Argument errors are thrown by the call; cancellation is thrown by the returned task; configuration errors are
  never thrown.

### Design

```mermaid
flowchart TD
    SettingsResolver --> SettingsLoader
    SettingsResolver --> SettingsLocator
    SettingsLoader --> SettingsModel
```

`SettingsLoader` uses `SettingsModel` for the presets and the overlay and for the settings that it returns.
`SettingsModel` and `SettingsLocator` depend on no other unit of the subsystem; the locator is independent of
the loader because the caller decides which file to load (an explicit file, a discovered file, or none).
`SettingsResolver` is that caller for the common case: it applies the precedence of the tool on top of the loader
and the locator, and adds the settings root.

The subsystem uses the `Rules` and `FileSelection` subsystems: the loader creates rules through the rule catalog to
validate the options of the implemented rules, and stores the option values as the `OptionValue` of the `Rules`
subsystem, so a configuration that loads is a configuration whose rules can be created. Ignore sets are
`IgnorePatternSet` values of the `FileSelection` subsystem. The Rules subsystem is the only place that knows which
options a rule has; a rule that becomes implemented is validated here without a change to this subsystem.

The loader reads a configuration from the events of the SharpYaml parser, which is why the subsystem depends on the
SharpYaml OTS item. The use is confined to the loader: no SharpYaml type appears in a public signature.

Settings are applied in layers. A file's own rules, ignore sets, file patterns, and locale are collected first
without regard to what it extends; the settings that it extends are resolved (a built-in configuration or another
file, loaded the same way), and the overlay applies the file's layer on top. A configuration that extends nothing
starts from settings with no rule enabled, as in yamllint.

The subsystem uses .NET base class library types and SharpYaml. Its public types are `SettingsLoader`,
`SettingsLoadResult`, `SettingsDiagnostic`, `SettingsLocator`, `SettingsResolver`, `SettingsResolveResult`,
`YamlLintSettings`, `RuleSettings`, and
`RuleLevel`; everything else is internal.
