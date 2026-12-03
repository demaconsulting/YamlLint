package YamlLintTool_PathHelpers {
    private import SoftwareItemMetadata::*;

    part def PathHelpers {
        doc /* Safe path-combination utility guarding against path-traversal, and output-folder creation. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint.Tool/Utilities/PathHelpers.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tool.Tests/Utilities/PathHelpersTests.cs");
            designFiles = ("docs/design/yamllint-tool/utilities/path-helpers.md");
            verificationFiles = ("docs/verification/yamllint-tool/utilities/path-helpers.md");
            requirementFiles = ("docs/reqstream/yamllint-tool/utilities/path-helpers.yaml");
        }
    }
}
