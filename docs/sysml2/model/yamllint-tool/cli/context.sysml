package YamlLintTool_Context {
    private import SoftwareItemMetadata::*;

    part def Context {
        doc /* Command-line argument parser and I/O owner for one tool invocation. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.YamlLint.Tool/Cli/Context.cs",
                "src/DemaConsulting.YamlLint.Tool/Cli/OutputFormat.cs"
            );
            testFiles = (
                "test/DemaConsulting.YamlLint.Tool.Tests/Cli/ContextTests.cs",
                "test/DemaConsulting.YamlLint.Tool.Tests/TestSupport/FailingStream.cs"
            );
            designFiles = ("docs/design/yamllint-tool/cli/context.md");
            verificationFiles = ("docs/verification/yamllint-tool/cli/context.md");
            requirementFiles = ("docs/reqstream/yamllint-tool/cli/context.yaml");
        }
    }

    // The log file is opened only after its missing folder is created
    dependency Context to YamlLintTool_PathHelpers::PathHelpers;
}
