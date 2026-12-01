package YamlLint_FileSelectionSubsystem {
    public import YamlLint_IgnorePatternSet::*;
    public import YamlLint_FileSelector::*;
    private import SoftwareItemMetadata::*;

    part def FileSelectionSubsystem {
        doc /* The gitignore-style pattern matcher and the selection of the files to lint from the paths a user names. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.YamlLint.Tests/FileSelection/FileSelectionSubsystemTests.cs");
            designFiles = ("docs/design/yamllint/file-selection.md");
            verificationFiles = ("docs/verification/yamllint/file-selection.md");
            requirementFiles = ("docs/reqstream/yamllint/file-selection.yaml");
        }

        part ignorePatternSet : IgnorePatternSet;
        part fileSelector : FileSelector;
    }
}
