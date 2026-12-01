package YamlLintTool_CliSubsystem {
    public import YamlLintTool_Context::*;
    public import YamlLintTool_HelpCommand::*;
    public import YamlLintTool_LintCommand::*;
    public import YamlLintTool_FixCommand::*;
    public import YamlLintTool_ProblemFormatter::*;
    private import SoftwareItemMetadata::*;

    part def CliSubsystem {
        doc /* Command-line argument parsing, output-channel management, exit-code tracking, the built-in help command, and the lint and fix commands with their output formats. */

        metadata info : SoftwareInfo {
            testFiles = (
                "test/DemaConsulting.YamlLint.Tool.Tests/Cli/CliSubsystemTests.cs",
                "test/DemaConsulting.YamlLint.Tool.Tests/TestSupport/FailingStream.cs"
            );
            designFiles = ("docs/design/yamllint-tool/cli.md");
            verificationFiles = ("docs/verification/yamllint-tool/cli.md");
            requirementFiles = ("docs/reqstream/yamllint-tool/cli.yaml");
        }

        part context : Context;
        part helpCommand : HelpCommand;
        part lintCommand : LintCommand;
        part fixCommand : FixCommand;
        part problemFormatter : ProblemFormatter;
    }
}
