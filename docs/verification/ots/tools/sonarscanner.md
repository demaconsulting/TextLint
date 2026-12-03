## SonarScanner Verification

This document provides the verification evidence for the `SonarScanner` OTS software item.

### Required Functionality

dotnet-sonarscanner submits the static analysis and code coverage of the build to SonarCloud, whose quality
gate SonarMark reports in the Code Quality document.

### Verification Approach

SonarScanner has no self-validation, so it is verified by the evidence of its CI run. After the
`dotnet dotnet-sonarscanner end` step, the CI build job runs
`dotnet fileassert --results artifacts/fileassert-sonarscanner-{os}.trx sonarscanner`, which asserts that the
scanner wrote its `report-task.txt` file with the identifier of the analysis task it submitted to SonarCloud.

### Test Scenarios

#### SonarScanner_AnalysisSubmitted

**Scenario**: The build job runs the SonarScanner `begin` and `end` steps around the build and tests.

**Expected**: `.sonarqube/**/report-task.txt` exists and contains `ceTaskId=`.

**Requirement coverage**: `TextLint-OTS-SonarScanner-Analysis`.
