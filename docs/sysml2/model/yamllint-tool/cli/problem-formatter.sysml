package YamlLintTool_ProblemFormatter {
    private import SoftwareItemMetadata::*;

    part def ProblemFormatter {
        doc /* Writes the problems of a lint run, or the problems that remain after a fix run with the fix object of the JSON report, and the list of selected files, in the standard, parsable, GitHub, or JSON format. Formats only. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.YamlLint.Tool/Cli/ProblemFormatter.cs",
                "src/DemaConsulting.YamlLint.Tool/Cli/ReportedFailure.cs"
            );
            testFiles = ("test/DemaConsulting.YamlLint.Tool.Tests/Cli/ProblemFormatterTests.cs");
            designFiles = ("docs/design/yamllint-tool/cli/problem-formatter.md");
            verificationFiles = ("docs/verification/yamllint-tool/cli/problem-formatter.md");
            requirementFiles = ("docs/reqstream/yamllint-tool/cli/problem-formatter.yaml");
        }
    }

    // The problems and the problem model come from the linter result
    dependency ProblemFormatter to YamlLint_YamlLinter::YamlLinter;
    // The fix object of the JSON report describes the result of the fixer
    dependency ProblemFormatter to YamlLint_YamlFixer::YamlFixer;
    // The format, options, and output channel belong to the context
    dependency ProblemFormatter to YamlLintTool_Context::Context;
}
