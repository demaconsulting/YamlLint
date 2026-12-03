## LintMark Verification

This document provides the verification evidence for the `LintMark` OTS software item. Requirements for this OTS
item are defined in the LintMark OTS Software Requirements document.

### Required Functionality

LintMark reports Markdown files that violate the rules of `.lintmark.yaml` (the CI merge gate) and rewrites fixable
problems in place when `fix.ps1` runs it locally.

### Verification Approach

LintMark is verified by its self-validation. The CI quality-checks job runs
`dotnet lintmark --validate --results artifacts/lintmark-self-validation.trx`, which exercises the built-in test
suite and records the results for ReqStream. The same job then runs `lint.ps1 -All`, which lints every Markdown
file and fails the build on any finding.

### Test Scenarios

#### LintMark_CleanFileNoFindings

**Scenario**: LintMark checks a well-formed file. **Expected**: no finding is reported.

**Requirement coverage**: `YamlLint-OTS-LintMark-Lint`.

#### LintMark_ViolationsReported

**Scenario**: LintMark checks a file with rule violations. **Expected**: each violation is reported.

**Requirement coverage**: `YamlLint-OTS-LintMark-Lint`.

#### LintMark_ConfigurationHonored

**Scenario**: LintMark runs with a configuration file. **Expected**: the configured rules are applied.

**Requirement coverage**: `YamlLint-OTS-LintMark-Lint`.

#### LintMark_FixRewritesToCanonicalForm

**Scenario**: LintMark runs in fix mode on a file with fixable problems. **Expected**: the file is rewritten to its
canonical form.

**Requirement coverage**: `YamlLint-OTS-LintMark-Fix`.

### Acceptance Criteria

N/A - This OTS item is considered verified when its self-validation tests pass in the CI pipeline.
