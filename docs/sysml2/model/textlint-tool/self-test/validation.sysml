package TextLintTool_Validation {
    private import SoftwareItemMetadata::*;

    part def Validation {
        doc /* Orchestrates the self-validation test suite and reports pass/fail results. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.TextLint.Tool/SelfTest/Validation.cs");
            testFiles = ("test/DemaConsulting.TextLint.Tool.Tests/SelfTest/ValidationTests.cs");
            designFiles = ("docs/design/textlint-tool/self-test/validation.md");
            verificationFiles = ("docs/verification/textlint-tool/self-test/validation.md");
            requirementFiles = ("docs/reqstream/textlint-tool/self-test/validation.yaml");
        }
    }

    // Writes the self-validation results as TRX or JUnit XML
    dependency ValidationUsesTestResults from Validation to OtsDependencies::TestResults;
}
