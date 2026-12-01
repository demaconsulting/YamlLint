package YamlLint_YamlLinter {
    private import SoftwareItemMetadata::*;

    part def YamlLinter {
        doc /* The public entry point of linting: lints a text or the files of a request and returns the problems, failures, and counts. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.YamlLint/Linting/YamlLinter.cs",
                "src/DemaConsulting.YamlLint/Linting/LintProblem.cs",
                "src/DemaConsulting.YamlLint/Linting/LintResult.cs",
                "src/DemaConsulting.YamlLint/Linting/LintFilesRequest.cs"
            );
            testFiles = (
                "test/DemaConsulting.YamlLint.Tests/Linting/YamlLinterTests.cs",
                "test/DemaConsulting.YamlLint.Tests/Linting/YamlLinterFilesTests.cs"
            );
            designFiles = ("docs/design/yamllint/linting/yaml-linter.md");
            verificationFiles = ("docs/verification/yamllint/linting/yaml-linter.md");
            requirementFiles = ("docs/reqstream/yamllint/linting/yaml-linter.yaml");
        }
    }

    // The files to lint are selected with the file selector
    dependency YamlLinter to YamlLint_FileSelector::FileSelector;
    // Each file is decoded into text
    dependency YamlLinter to YamlLint_SourceReader::SourceReader;
    // Each document is checked with the configured rules
    dependency YamlLinter to YamlLint_DocumentLinter::DocumentLinter;
    // The settings select the files and configure the rules
    dependency YamlLinter to YamlLint_SettingsModel::SettingsModel;
}
