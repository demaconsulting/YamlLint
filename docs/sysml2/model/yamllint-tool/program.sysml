package YamlLintTool_Program {
    private import SoftwareItemMetadata::*;

    part def Program {
        doc /* Entry point and execution orchestrator. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint.Tool/Program.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tool.Tests/ProgramTests.cs");
            designFiles = ("docs/design/yamllint-tool/program.md");
            verificationFiles = ("docs/verification/yamllint-tool/program.md");
            requirementFiles = ("docs/reqstream/yamllint-tool/program.yaml");
        }
    }

    // Every run that is not version, help, or self-validation is a lint run
    dependency Program to YamlLintTool_LintCommand::LintCommand;
}
