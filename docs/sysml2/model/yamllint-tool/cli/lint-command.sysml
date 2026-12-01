package YamlLintTool_LintCommand {
    private import SoftwareItemMetadata::*;

    part def LintCommand {
        doc /* Runs the lint command: resolves the configuration, calls the library to lint the files, reports failures, and sets the exit code. Contains no linting logic. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint.Tool/Cli/LintCommand.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tool.Tests/Cli/LintCommandTests.cs");
            designFiles = ("docs/design/yamllint-tool/cli/lint-command.md");
            verificationFiles = ("docs/verification/yamllint-tool/cli/lint-command.md");
            requirementFiles = ("docs/reqstream/yamllint-tool/cli/lint-command.yaml");
        }
    }

    // The configuration is resolved (explicit file, explicit data, nearest file, or defaults) by the settings resolver
    dependency LintCommand to YamlLint_SettingsResolver::SettingsResolver;
    // The files that --list-files prints are selected by the file selector
    dependency LintCommand to YamlLint_FileSelector::FileSelector;
    // The files are linted by the library
    dependency LintCommand to YamlLint_YamlLinter::YamlLinter;
    // With --fix the files are handed to the fix command
    dependency LintCommand to YamlLintTool_FixCommand::FixCommand;
    // The result is written in the selected format
    dependency LintCommand to YamlLintTool_ProblemFormatter::ProblemFormatter;
    // The options, output channels, and exit code belong to the context
    dependency LintCommand to YamlLintTool_Context::Context;
}
