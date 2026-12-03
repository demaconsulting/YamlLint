# Using the Library

The `DemaConsulting.YamlLint` package performs the same linting and fixing without the command line; install it with
`dotnet add package DemaConsulting.YamlLint`. `YamlLinter` is the entry point. `SettingsResolver` finds and loads the
configuration that applies to a directory exactly as the tool does, and gives the `SettingsRoot` that the ignore
patterns are relative to. Configuration errors and unreadable files are returned in the results rather than thrown:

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

## Configuration

`SettingsResolver.ResolveAsync(workingDirectory, configFile, configData, cancellationToken)` uses the explicit
`configFile` if one is given, else the explicit `configData` (a preset name or YAML text), else the nearest
`.yamllint`, `.yamllint.yaml`, or `.yamllint.yml` of the working directory or its parents, else the `default` preset.
Its result has `Settings`, `Diagnostics`, `SettingsRoot`, and `ConfigFile`. Other entry points are
`SettingsLoader.LoadFileAsync`, `SettingsLoader.Parse`, and `SettingsLoader.ParseConfigData` (configuration from a
file or from text), `SettingsLocator.Find` (the search alone), `YamlLintSettings.Default` and
`YamlLintSettings.Relaxed` (the presets), and `YamlLinter.LintText` (lint a string). `LintResult` carries the
problems, the file failures (`FileFailure`, in the `DemaConsulting.YamlLint.FileSelection` namespace), the number of
files checked, and the error and warning counts. The path of a configuration problem (`SettingsDiagnostic.FilePath`)
is the path as it was passed in, and the full path for a file that the search found.

## Fixing

`YamlFixer` (namespace `DemaConsulting.YamlLint.Fixing`) fixes with the same settings: `FixText` fixes a string and
gives a `FixedFile` (the text before and after, the applied and refused fixes, the remaining problems, and
`ToUnifiedDiff()`), and `FixFilesAsync` fixes the files of a `FixFilesRequest` and writes the ones that changed
(`WriteChanges = false` is a dry run). `FixOptions.UnsafeFixes` (default `false`; pass it in
`FixFilesRequest.Options` or
to `FixText`) also applies the fixes of `truthy`, `octal-values`, `float-values`, and `key-ordering`, which change how a
value is written or the order of keys; `RuleCatalog.GetFixSafety` tells the rules with such fixes, and the rule
`key-duplicates` is never fixed. `LintProblem.Fixable` tells for every problem of a lint run whether a plain fix run has
a fix for it, and `LintProblem.UnsafeFixable` whether only a run with the unsafe fixes has one:

```csharp
using DemaConsulting.YamlLint.Configuration;
using DemaConsulting.YamlLint.Fixing;

FixedFile fixedFile = YamlFixer.FixText("key:   value   \n", "config/app.yaml", YamlLintSettings.Default);
Console.Write(fixedFile.FixedText); // "---" and then "key: value"
```

The `default` preset asks for `---` at the start of a document, so the fixed text starts with a `---` line.

## Threading and Cancellation

Settings, results, and problems are immutable and the linter keeps no state, so one settings instance can be
shared by many threads at once. `LintFilesAsync` honors its `CancellationToken` by throwing
`OperationCanceledException` (it may be a `TaskCanceledException`); a token that is already canceled cancels the run
before any file is checked. Files are linted in a deterministic order: the paths in the order given, and the files
below a folder in ordinal order of their relative path. The options of each rule and their valid ranges are listed in
the `DemaConsulting.YamlLint.Rules` API page and in the help card of the rule (`yamllint help line-length`).

## API Reference

The API reference ships **inside the `DemaConsulting.YamlLint` NuGet package**, in the package's `api/` folder, as
Markdown generated from the XML doc comments by ApiMark and organized for gradual disclosure, so a developer or a
coding agent can read one small page at a time. Start at `api/api.md` (the index, one row per namespace), open a
namespace page for an overview, the common usage steps, and a complete example, then follow the links to type and
member pages. For example, `DemaConsulting.YamlLint.Linting` shows the whole path from configuration discovery to an
exit code, and `DemaConsulting.YamlLint.Configuration` shows how to resolve, load, and change settings. To read it from
a restored package, open the package folder in the NuGet global-packages cache (for example
`~/.nuget/packages/demaconsulting.yamllint/<version>/api/api.md`), or unzip the `.nupkg`. When building from source,
the same files are written to `src/DemaConsulting.YamlLint/api/` (not checked in), and the XML documentation file that
IntelliSense uses ships next to the assembly.
