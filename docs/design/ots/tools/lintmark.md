## LintMark

This document describes the integration and usage design for the `LintMark` OTS software item.

### Purpose

LintMark (`DemaConsulting.LintMark`) checks and formats the Markdown files of the repository, so the documentation
compiled into the release documents keeps a consistent structure and formatting.

### Features Used

- Markdown linting with the rules of `.lintmark.yaml` and `.editorconfig`
- Fix mode (`--fix`), which rewrites fixable problems in place
- Built-in self-validation suite (`--validate`)

### Integration Pattern

LintMark is consumed as a dotnet tool restored from the tool manifest. `lint.ps1` runs it as part of the CI merge
gate and fails on any finding; `fix.ps1` runs it in fix mode on the developer's machine. CI never fixes files. The
CI quality-checks job runs `dotnet lintmark --validate --results artifacts/lintmark-self-validation.trx` to
produce its qualification evidence.
