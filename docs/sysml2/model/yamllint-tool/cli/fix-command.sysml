package YamlLintTool_FixCommand {
    private import SoftwareItemMetadata::*;

    part def FixCommand {
        doc /* Runs the fix command: calls the library to fix the files, reports what changed and what remains, and sets the exit code. Contains no fixing logic. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint.Tool/Cli/FixCommand.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tool.Tests/Cli/FixCommandTests.cs");
            designFiles = ("docs/design/yamllint-tool/cli/fix-command.md");
            verificationFiles = ("docs/verification/yamllint-tool/cli/fix-command.md");
            requirementFiles = ("docs/reqstream/yamllint-tool/cli/fix-command.yaml");
        }
    }

    // The files are fixed, and the changed ones written, by the library
    dependency FixCommand to YamlLint_YamlFixer::YamlFixer;
    // The problems that remain, and the fix object of the JSON report, are written in the selected format
    dependency FixCommand to YamlLintTool_ProblemFormatter::ProblemFormatter;
    // The options, output channels, and exit code belong to the context
    dependency FixCommand to YamlLintTool_Context::Context;
    // The exit code is computed from the remaining problems as for a lint run
    dependency FixCommand to YamlLintTool_LintCommand::LintCommand;
}
