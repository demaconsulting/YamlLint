# Installation

The command-line tool is the NuGet package **`DemaConsulting.YamlLint.Tool`** (the command is `yamllint`). Install it
in a local tool manifest, which is the recommended way for a repository, and run it with `dotnet yamllint`:

```bash
dotnet new tool-manifest
dotnet tool install DemaConsulting.YamlLint.Tool
dotnet yamllint --version
```

For CI or for one machine, install it globally and run it as `yamllint`:

```bash
dotnet tool install --global DemaConsulting.YamlLint.Tool
yamllint --version
```

> **Do not install the wrong package.** `DemaConsulting.YamlLint` (without `.Tool`) is the library, which cannot be
> installed as a tool, and `pip install yamllint` installs Python's yamllint, a different program with the same command
> name. If both Python's tool and this tool are installed globally, the one earlier on `PATH` runs, so prefer the local
> tool manifest and `dotnet yamllint`, or install this tool with `--tool-path <dir>` and run it by full path.

The reusable library is published separately as the `DemaConsulting.YamlLint` NuGet package, for applications that
want to embed YamlLint rather than run the command-line tool; see *Using the Library*.

```bash
dotnet add package DemaConsulting.YamlLint
```

The tool runs on .NET 10 on Windows, Linux, and macOS. The library targets .NET 10 and .NET 11.
