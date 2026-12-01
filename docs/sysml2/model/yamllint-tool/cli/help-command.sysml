package YamlLintTool_HelpCommand {
    private import SoftwareItemMetadata::*;

    part def HelpCommand {
        doc /* Built-in help command: answers the help verb from the help cards embedded in the assembly. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint.Tool/Cli/HelpCommand.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tool.Tests/Cli/HelpCommandTests.cs", "test/DemaConsulting.YamlLint.Tool.Tests/TestSupport/HelpExampleFixtures.cs");
            designFiles = ("docs/design/yamllint-tool/cli/help-command.md");
            verificationFiles = ("docs/verification/yamllint-tool/cli/help-command.md");
            requirementFiles = ("docs/reqstream/yamllint-tool/cli/help-command.yaml");
        }
    }

    // Serves the help command from the cards embedded in the assembly
    dependency HelpCommand to OtsDependencies::HelpCards;
}
