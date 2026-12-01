package YamlLintTool_SelfTestSubsystem {
    public import YamlLintTool_Validation::*;
    private import SoftwareItemMetadata::*;

    part def SelfTestSubsystem {
        doc /* Self-validation framework exercising the tool's own capabilities on demand. */

        metadata info : SoftwareInfo {
            testFiles = (
                "test/DemaConsulting.YamlLint.Tool.Tests/SelfTest/SelfTestSubsystemTests.cs",
                "test/DemaConsulting.YamlLint.Tool.Tests/TestSupport/ResultsFileAssert.cs"
            );
            designFiles = ("docs/design/yamllint-tool/self-test.md");
            verificationFiles = ("docs/verification/yamllint-tool/self-test.md");
            requirementFiles = ("docs/reqstream/yamllint-tool/self-test.yaml");
        }

        part validation : Validation;
    }
}
