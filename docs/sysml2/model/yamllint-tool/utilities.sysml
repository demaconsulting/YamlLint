package YamlLintTool_UtilitiesSubsystem {
    public import YamlLintTool_PathHelpers::*;
    private import SoftwareItemMetadata::*;

    part def UtilitiesSubsystem {
        doc /* Shared, independently testable helper functions used by other subsystems. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.YamlLint.Tool.Tests/Utilities/UtilitiesSubsystemTests.cs");
            designFiles = ("docs/design/yamllint-tool/utilities.md");
            verificationFiles = ("docs/verification/yamllint-tool/utilities.md");
            requirementFiles = ("docs/reqstream/yamllint-tool/utilities.yaml");
        }

        part pathHelpers : PathHelpers;
    }
}
