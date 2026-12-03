## SonarScanner Verification

This document provides the verification evidence for the `SonarScanner` OTS software item. Requirements for this
OTS item are defined in the SonarScanner OTS Software Requirements document.

### Required Functionality

SonarScanner submits the analysis and coverage of the CI build to SonarCloud, whose quality gate SonarMark reports in
the Code Quality document.

### Verification Approach

SonarScanner has no self-validation, so it is verified by the evidence of its CI run. After the
`dotnet dotnet-sonarscanner end` step, the CI build job runs
`dotnet fileassert --results artifacts/fileassert-sonarscanner-{os}.trx sonarscanner`, which asserts that the
scanner wrote its `report-task.txt` file with the identifier of the analysis task it submitted to SonarCloud.

### Test Scenarios

#### SonarScanner_AnalysisSubmitted

**Scenario**: The CI build job runs the SonarScanner `begin` and `end` steps around the build and tests.

**Expected**: `.sonarqube/**/report-task.txt` exists and contains `ceTaskId=`.

**Requirement coverage**: `YamlLint-OTS-SonarScanner-Analysis`.

### Acceptance Criteria

N/A - This OTS item is considered verified when its FileAssert test passes in the CI pipeline.
