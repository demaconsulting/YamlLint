---
name: yamllint
schema: 2
title: YamlLint
summary: Built-in help of the YamlLint YAML linter.
---
{{tool}} is a YAML linter for .NET. It lints YAML files with yamllint-compatible configuration; fixing is not yet
implemented. Run `{{tool}} [options] [paths...]` to lint; it prints nothing when the files are clean, and its exit
code is 0 when no error-level problem was found. It also offers self-validation for regulated projects, and this
built-in help.

Start with `{{tool}} help getting-started`. When a report names a rule, run `{{tool}} help <rule>`, such as
`{{tool}} help line-length`, to see what the rule checks and how to fix the problem. The only command is
`{{tool}} help`, which must be the first argument.
