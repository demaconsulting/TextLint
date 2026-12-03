## TestResults Verification

This document provides the verification evidence for the DemaConsulting.TestResults OTS software item.
Requirements for this OTS item are defined in the TestResults OTS Software Requirements document.

### Required Functionality

TestResults (`TextLint-OTS-TestResults-Trx` and `TextLint-OTS-TestResults-JUnit`) shall serialize the
self-validation results of the `textlint` tool to TRX and JUnit XML files.

### Verification Approach

TestResults has no self-validation mode, so it is verified by the `Validation` tests in
`DemaConsulting.TextLint.Tool.Tests`, which run the real self-validation with the real library and
check the files it writes. No test double replaces the library. The tests run in `build.ps1` and in
the CI build job on every operating system of the matrix, and the CI integration-test job also writes
the self-validation results of the packaged tool through the library.

### Test Scenarios

#### Validation_Run_WithTrxResultsFile_WritesTrxFile

**Scenario**: Self-validation runs with a `.trx` results path.

**Expected**: A TRX test run is written that names the self-validation tests.

**Requirement coverage**: `TextLint-OTS-TestResults-Trx`.

#### Validation_Run_WithXmlResultsFile_WritesXmlFile

**Scenario**: Self-validation runs with a `.xml` results path.

**Expected**: A JUnit XML document is written that names the self-validation tests.

**Requirement coverage**: `TextLint-OTS-TestResults-JUnit`.
