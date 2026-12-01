### SettingsResolver

![Configuration Structure](ConfigurationView.svg)

#### Purpose

`SettingsResolver` decides which configuration applies to a lint run and loads it, so that the command-line tool and
any program that embeds the library apply a project's configuration in exactly the same way. It also reports the
directory that the ignore patterns of the settings are relative to, which the settings themselves do not carry and
which the linting request needs.

#### Data Model

The unit has no state. Its result type, `SettingsResolveResult`, is immutable and has the members `Settings` (the
settings, or `null` when the configuration has errors), `Diagnostics` (every error; empty on success),
`SettingsRoot` (the full path of the directory that the ignore patterns are relative to), `ConfigFile` (the path of
the configuration file that was loaded, or `null`), and `Succeeded`.

#### Key Methods

**ResolveAsync(workingDirectory, configFile, configData, cancellationToken)**: Resolves and loads the
configuration.

- *Parameters*: the working directory, where the search starts, against which inline data resolves relative paths,
  and which is the root when no file is used; the explicit configuration file or `null`; the explicit
  configuration data or `null`; a cancellation token.
- *Returns*: a task that gives the `SettingsResolveResult`.
- *Preconditions*: `workingDirectory` is neither `null` nor empty, and `configFile` is not empty.
- *Postconditions*: the result has either settings or diagnostics, never both, and always a `SettingsRoot`.

Algorithm: (1) validate the arguments in the call itself, so that an argument error is thrown by the call and not
by the returned task; (2) throw `OperationCanceledException` from the task when the token is already canceled;
(3) when `configFile` is given, load it with `SettingsLoader.LoadFileAsync`; the root is the directory of its full
path. A relative `configFile` argument is resolved against the current directory of the process, as in the loader;
the paths that the configuration contains (`extends` and `ignore-from-file`) are relative to the directory of the
configuration file, not to the current directory; (4) otherwise,
when `configData` is given, load it with `SettingsLoader.ParseConfigData`, with the full working directory as the
base for relative paths; the root is the full working directory; (5) otherwise search with
`SettingsLocator.Find(workingDirectory)`: a found file is loaded as in step 3 (its diagnostics name it by its full
path), and when there is none the result has `YamlLintSettings.Default` and the full working directory as root.
An explicit file wins over explicit data, which is ignored.

#### Error Handling

Configuration errors, including a missing or unreadable file, are returned as diagnostics, as the loader returns
them. A `null` or empty working directory, and an empty file name, throw `ArgumentNullException` or
`ArgumentException` from the call. A canceled token makes the task throw `OperationCanceledException`.

#### Dependencies

- **SettingsLoader** — loads files and configuration data.
- **SettingsLocator** — finds the nearest configuration file.
- **SettingsModel** (`YamlLintSettings`) — the default settings.
- **.NET BCL** — `Path`.

#### Callers

- **LintCommand** (tool) — resolves the configuration of a lint run.
- Applications that embed the library.
