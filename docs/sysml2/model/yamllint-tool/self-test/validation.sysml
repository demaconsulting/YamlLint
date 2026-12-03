package YamlLintTool_Validation {
    private import SoftwareItemMetadata::*;

    part def Validation {
        doc /* Orchestrates the self-validation test suite and reports pass/fail results. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint.Tool/SelfTest/Validation.cs");
            testFiles = (
                "test/DemaConsulting.YamlLint.Tool.Tests/SelfTest/ValidationTests.cs",
                "test/DemaConsulting.YamlLint.Tool.Tests/TestSupport/ResultsFileAssert.cs"
            );
            designFiles = ("docs/design/yamllint-tool/self-test/validation.md");
            verificationFiles = ("docs/verification/yamllint-tool/self-test/validation.md");
            requirementFiles = ("docs/reqstream/yamllint-tool/self-test/validation.yaml");
        }
    }

    // The self-test results are recorded in the TestResults model and written as TRX or JUnit XML
    dependency Validation to OtsDependencies::TestResults;

    // Temporary file paths are combined safely, and the missing folder of the results file is created
    dependency Validation to YamlLintTool_PathHelpers::PathHelpers;
}
