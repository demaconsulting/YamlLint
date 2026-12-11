---
title: Getting started
summary: Install the tool, lint your YAML in five minutes, and find the other topics.
aliases:
  - start
  - quickstart
  - examples
  - install
  - installation
  - setup
  - ci
  - pip
tags:
  - tutorial
order: 1
see-also:
  - command-line
  - configuration
  - rules
  - fixing
  - output-formats
  - migration
  - self-validation
examples:
  - name: install-local
    kind: snippet
    language: shell
    save-as: install-local.sh
    description: Add the tool to the tool manifest of a repository, then run it as dotnet yamllint.
    content: |
      dotnet new tool-manifest
      dotnet tool install DemaConsulting.YamlLint.Tool
      dotnet yamllint --version
  - name: install-global
    kind: snippet
    language: shell
    save-as: install-global.sh
    description: Install the tool for one machine or a CI job, then run it as yamllint.
    content: |
      dotnet tool install --global DemaConsulting.YamlLint.Tool
      yamllint --version
  - name: ci-steps
    kind: snippet
    language: yaml
    save-as: ci-steps.yaml
    description: GitHub Actions steps that set up .NET, restore the tools of the tool manifest, and lint the repository.
    content: |
      - name: Check out the repository
        uses: actions/checkout@v4
      - name: Set up .NET 10
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: 10.x
      - name: Restore the tools of the tool manifest
        run: dotnet tool restore
      - name: Lint the YAML files
        run: dotnet yamllint --strict .
  - name: version
    kind: command
    language: shell
    description: Print the version and exit.
    content: '{{tool}} --version'
  - name: validate
    kind: command
    language: shell
    description: Run the built-in self-tests. Exits 0 when every test passes.
    content: '{{tool}} --validate'
    expect: 'Failed: 0'
  - name: sample
    kind: source
    language: yaml
    save-as: sample.yaml
    description: A file with one problem, a line of 98 characters.
    content: |
      ---
      description: This sentence has many separate words, so this line is longer than eighty characters.
  - name: lint-sample
    kind: command
    language: shell
    description: Lint the file. The report names the problem and its rule. Exits 1.
    content: '{{tool}} sample.yaml'
    exit: 1
    expect: 'line too long (98 > 80 characters)  (line-length)'
  - name: lint-json
    kind: command
    language: shell
    description: The same report as JSON, which a program or an agent can read. Exits 1.
    content: '{{tool}} -f json sample.yaml'
    exit: 1
    expect: '"rule": "line-length"'
  - name: rule-help
    kind: command
    language: shell
    description: Read what the rule checks and how to fix the problem.
    content: '{{tool}} help line-length'
    expect: 'How to fix'
  - name: topic
    kind: command
    language: shell
    description: Print a help topic, here the list of options.
    content: '{{tool}} help command-line'
    expect: '--validate'
---
{{tool}} lints YAML files and reports problems; it changes a file only when
you run it with --fix. Apart from the files it lints, it uses only a
temporary folder, for --validate.

1. Install it in your repository as a local tool. The package is
   `DemaConsulting.YamlLint.Tool`, the command is `yamllint`, and it needs
   the .NET 10 SDK or later. A local tool runs as `dotnet {{tool}}`, as in
   every command below:

   ```shell
   dotnet new tool-manifest
   dotnet tool install DemaConsulting.YamlLint.Tool
   ```

   Do not install `DemaConsulting.YamlLint` (that is the library for
   programs), and do not run `pip install yamllint` (that is Python's
   yamllint, a different program with the same command name).

2. Lint every YAML file below the current folder, or name a file. A clean
   run prints nothing and exits 0:

   ```shell
   dotnet {{tool}}
   dotnet {{tool}} path/to/file.yaml
   ```

   A file with a line of 98 characters (full file: [[#sample]]) prints:

   ```text
   sample.yaml
     2:81  error    line too long (98 > 80 characters)  (line-length)
   ```

   Read it as `line:column  level  message  (rule)`. The exit code is 1
   because the level is `error`.

3. Fix the formatting problems that have a safe fix. Add --dry-run first to
   see the change without writing it:

   ```shell
   dotnet {{tool}} --fix --dry-run
   dotnet {{tool}} --fix
   ```

   To fix a problem by hand, or one that no fix repairs, print the card of
   the rule in the parentheses. The card says what the rule checks, whether
   --fix fixes it, shows a failing and a corrected example, and lists the
   options:

   ```shell
   dotnet {{tool}} help line-length
   ```

   Change the file and lint again until the exit code is 0 (more in
   [[fixing]], which also explains --unsafe-fixes, which rewrites values and
   sorts keys).

4. Choose the settings. Without a configuration the preset `default`
   applies. To change a rule, save a `.yamllint.yaml` in your project
   folder (the file: [[configuration]]; the 23 rules and which are checked:
   [[rules]]; comments that skip a line or a file: [[directives]]):

   ```yaml
   extends: default
   rules:
     line-length:
       max: 120
   ```

5. Check the installed tool with its built-in self-tests (more in
   [[self-validation]]), and print its version:

   ```shell
   dotnet {{tool}} --validate
   dotnet {{tool}} --version
   ```

Print any help topic with `dotnet {{tool}} help TOPIC`, find one with
`dotnet {{tool}} help --search WORDS`, and add --json to get any help answer
as JSON.

The other topics write commands as `{{tool}} ...`, the global form; with a
local tool, start them with `dotnet {{tool}}`.

## Install details

Skip `dotnet new tool-manifest` when `.config/dotnet-tools.json` exists, and
commit that file. A CI job then runs `dotnet tool restore` first and
`dotnet yamllint` after it (the steps: [[#ci-steps]]). For one machine, or
for CI without a manifest, install it globally and run it as `yamllint`:

```shell
dotnet tool install --global DemaConsulting.YamlLint.Tool
```

## In CI or from a program

In GitHub Actions the default `-f auto` picks the `github` format, which marks
the lines in a pull request (full steps that restore the local tool and run
`dotnet yamllint`: [[#ci-steps]]). `-f json` gives a report with a `helpCommand` for
each problem (more in [[output-formats]]). Exit code 0 means no errors, 1
means errors or a failure, and 2 means only warnings with --strict.

This help describes {{tool}} {{version}}.
