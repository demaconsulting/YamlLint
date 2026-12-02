# Introduction

The diagram below shows how YamlLint is used: prepare the YAML files and an optional `.yamllint.yaml`, run
`yamllint` locally, in CI, or from an AI agent, read the problems in one of four formats together with the exit code,
and use them to fix the files, gate a pipeline, or annotate a GitHub pull request.

![YamlLint workflow in four steps. Prepare inputs: YAML files, an optional .yamllint.yaml, the yaml-files patterns, and
yamllint comment directives. Run yamllint, optionally with --fix, on files and folders, with a config file or preset, a
report format, and --strict, locally, in CI, or from AI agents. Get the outputs: problems as file:line:col, one of four
formats, a helpCommand in json that names the rule help, and an exit code of 0, 1, or 2. Use them to fix the files with
--fix or by hand, as a CI quality gate, for GitHub annotations, and for AI agents that read the rule help. Tool
qualification evidence comes from yamllint --validate --results results.trx.](workflow.svg)

## Purpose

YamlLint is a YAML linter and fixer for .NET, delivered as the `DemaConsulting.YamlLint` .NET library and the
`DemaConsulting.YamlLint.Tool` .NET tool (command `yamllint`), which is a thin command-line front-end over the
library. It is a .NET equivalent of Python's yamllint and yamlfix, reading yamllint-compatible `.yamllint.yaml`
configuration, so a project can lint and fix its YAML without installing Python.

## Scope

This user guide covers:

- Installation of the tool and the library (see *Installation*)
- Linting files and folders, the built-in `yamllint help` command, all command-line options, the report formats, and
  the exit codes, including use in CI (see *Usage*)
- The configuration: discovery, presets, `extends`, `ignore`, `yaml-files`, and the directive comments that suppress
  problems (see *Configuration*)
- The 23 rules, their options, and which of them `--fix` fixes (see *Rules*)
- Fixing files with `--fix`, previewing the changes with `--dry-run`, and what is refused or left (see
  *Fixing Files*)
- Using the library and its API reference (see *Using the Library*)
- Using the tool from AI agents (see *Using YamlLint with AI Agents*)
- Moving from Python's yamllint and yamlfix, with the known differences (see *Migrating from Python yamllint*)
- Examples, continuous compliance, and self-validation (see *Examples* and *Continuous Compliance and
  Self-Validation*)

The guide describes the released behavior of the tool only. The design and verification of YamlLint are documented in
separate documents.

## What YamlLint Does

YamlLint lints with all 23 of yamllint's rules (the line rules and the rules for document markers, spacing,
indentation, flow collections, comments, anchors, keys, and the values of scalars) and reports YAML that cannot be
parsed. `yamllint --fix` fixes the problems of all the rules, some of them partly. A fix never changes what the YAML
loads to, with one deliberate exception: `key-ordering` reorders the keys of a mapping. A fix that would change the
loaded data is refused and reported with its reason, while the other fixes are still applied; the problems that remain
are reported. YAML that cannot be parsed is never changed: its `syntax` problem is reported and the file is left as it
is.

## References

N/A
