package YamlLint_FileSelector {
    private import SoftwareItemMetadata::*;

    part def FileSelector {
        doc /* Selects the files to lint from the paths a user names, applying the YAML file patterns and the ignore patterns. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.YamlLint/FileSelection/FileSelector.cs",
                "src/DemaConsulting.YamlLint/FileSelection/SelectionWalker.cs",
                "src/DemaConsulting.YamlLint/FileSelection/FileSelectionRequest.cs",
                "src/DemaConsulting.YamlLint/FileSelection/FileSelectionResult.cs",
                "src/DemaConsulting.YamlLint/FileSelection/SelectedFile.cs",
                "src/DemaConsulting.YamlLint/FileSelection/FileFailure.cs"
            );
            testFiles = ("test/DemaConsulting.YamlLint.Tests/FileSelection/FileSelectorTests.cs");
            designFiles = ("docs/design/yamllint/file-selection/file-selector.md");
            verificationFiles = ("docs/verification/yamllint/file-selection/file-selector.md");
            requirementFiles = ("docs/reqstream/yamllint/file-selection/file-selector.yaml");
        }
    }

    // The YAML file patterns and the ignore patterns are matched with the pattern set
    dependency FileSelector to YamlLint_IgnorePatternSet::IgnorePatternSet;
}
