package YamlLintTool_CliSubsystem {
    public import YamlLintTool_Context::*;
    public import YamlLintTool_HelpCommand::*;
    private import SoftwareItemMetadata::*;

    part def CliSubsystem {
        doc /* Command-line argument parsing, output-channel management, exit-code tracking, and the built-in help command. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.YamlLint.Tool.Tests/Cli/CliSubsystemTests.cs");
            designFiles = ("docs/design/yamllint-tool/cli.md");
            verificationFiles = ("docs/verification/yamllint-tool/cli.md");
            requirementFiles = ("docs/reqstream/yamllint-tool/cli.yaml");
        }

        part context : Context;
        part helpCommand : HelpCommand;
    }
}
