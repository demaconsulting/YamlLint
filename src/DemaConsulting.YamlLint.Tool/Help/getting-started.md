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
    description: GitHub Actions steps that set up .NET, install the tool package, and lint the repository.
    content: |
      - name: Check out the repository
        uses: actions/checkout@v4
      - name: Set up .NET 10
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: 10.x
      - name: Install the YamlLint tool
        run: dotnet tool install --global DemaConsulting.YamlLint.Tool
      - name: Lint the YAML files
        run: yamllint --strict .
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
{{tool}} {{version}} is a .NET tool (the NuGet package
`DemaConsulting.YamlLint.Tool`). It lints YAML files and reports
problems; it changes a file only when you run it with `--fix`. Apart from the
files it lints, it uses only
a temporary folder, for `--validate`.

1. **Install it.** The tool needs the .NET 10 SDK or later. The package is
   **`DemaConsulting.YamlLint.Tool`** and the command is `yamllint`. Do not
   install `DemaConsulting.YamlLint` (that is the library for programs), and
   do not run `pip install yamllint` (that is Python's yamllint, a different
   program with the same command name). For a repository, install it as a
   local tool: run the commands that
   [[#install-local]]
   prints (skip `dotnet new tool-manifest` when `.config/dotnet-tools.json`
   exists), commit that file, and run `dotnet yamllint` (a CI job then needs
   `dotnet tool restore` first). For CI without a manifest, or for one
   machine, install it globally, as
   [[#install-global]]
   shows, and run it as `yamllint`.

2. **Lint.** Run `yamllint` to lint every YAML file below the current
   folder, or `yamllint path/to/file.yaml`. A clean run prints nothing and
   exits 0. The file from
   [[#sample]]
   has a problem; the command from
   [[#lint-sample]]
   prints it:

   ```text
   sample.yaml
     2:81  error    line too long (98 > 80 characters)  (line-length)
   ```

   Read it as `line:column  level  message  (rule)`. The exit code is 1
   because the level is `error`.
3. **Fix it.** Run `yamllint --fix` to repair the formatting problems that have a safe fix; add
   `--dry-run` first to see the change without writing it (`yamllint help
   fixing` explains both, and `--unsafe-fixes`, which also rewrites values and
   sorts keys). To fix a problem by hand, or one that no fix
   repairs, run `yamllint help <rule>` with the rule from the
   parentheses, such as
   [[#rule-help]].
   The card says what the rule checks, whether `--fix` fixes it, shows a
   failing and a corrected example, and lists the options. Change the file and
   lint again until the exit code is 0.
4. **Choose the settings.** Without a configuration the preset `default`
   applies. To change a rule, save a `.yamllint.yaml` in your project
   folder:

   ```yaml
   extends: default
   rules:
     line-length:
       max: 120
   ```

   `yamllint help configuration` explains the file, `yamllint help rules`
   lists the 23 rules and which are checked, and `yamllint help directives`
   shows comments that skip a line or a file.
5. **Use it in CI or from a program.** In GitHub Actions the default
   `-f auto` picks the `github` format, which marks the lines in a pull
   request, as in the steps that
   [[#ci-steps]]
   prints (they install the tool package and run `yamllint`).
   `-f json` gives a report with a `helpCommand` for each problem;
   see `yamllint help output-formats`. Exit code 0 means no errors, 1 means
   errors or a failure, 2 means only warnings with `--strict`.
6. **Check the tool.** The command that
   [[#version]]
   prints shows the version. The command from
   [[#validate]]
   runs the built-in self-tests; see `yamllint help self-validation`.

Print any help topic with `yamllint help <topic>`, as in
[[#topic]].
Add `--search <words>` to find a topic, and `--json` to get any help answer
as JSON.
