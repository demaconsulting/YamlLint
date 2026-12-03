## TextLint Verification

This document provides the verification evidence for the `TextLint` OTS software item. Requirements for this OTS
item are defined in the TextLint OTS Software Requirements document.

### Required Functionality

TextLint spell-checks the files configured in `.textlint.yaml`, accepting the terms of its technical-term
dictionary, and fails the lint gate on a misspelled word.

### Verification Approach

TextLint is verified by its self-validation. The CI quality-checks job runs
`dotnet textlint --validate --results artifacts/textlint-self-validation.trx`, which exercises the built-in test
suite and records the results for ReqStream. The same job then runs `lint.ps1 -All`, which spell-checks the
repository and fails the build on any reported issue.

### Test Scenarios

#### TextLintTool_CheckCleanFile

**Scenario**: TextLint checks a correctly spelled file. **Expected**: no issue is reported.

**Requirement coverage**: `YamlLint-OTS-TextLint-SpellCheck`.

#### TextLintTool_CheckMisspelling

**Scenario**: TextLint checks a file with a misspelled word. **Expected**: the word is reported.

**Requirement coverage**: `YamlLint-OTS-TextLint-SpellCheck`.

#### TextLintTool_CheckSettingsFile

**Scenario**: TextLint runs with a settings file. **Expected**: the settings are read and applied.

**Requirement coverage**: `YamlLint-OTS-TextLint-SpellCheck`.

#### TextLintTool_CheckTechnicalTerms

**Scenario**: TextLint checks a file that uses dictionary terms. **Expected**: the terms are accepted.

**Requirement coverage**: `YamlLint-OTS-TextLint-SpellCheck`.

### Acceptance Criteria

N/A - This OTS item is considered verified when its self-validation tests pass in the CI pipeline.
