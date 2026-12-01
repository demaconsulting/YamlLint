package YamlLint_IgnorePatternSet {
    private import SoftwareItemMetadata::*;

    part def IgnorePatternSet {
        doc /* Gitignore-style pattern matcher that tells whether a path relative to a root is ignored. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.YamlLint/FileSelection/IgnorePatternSet.cs",
                "src/DemaConsulting.YamlLint/FileSelection/IgnorePattern.cs",
                "src/DemaConsulting.YamlLint/FileSelection/GlobSegment.cs"
            );
            testFiles = ("test/DemaConsulting.YamlLint.Tests/FileSelection/IgnorePatternSetTests.cs");
            designFiles = ("docs/design/yamllint/file-selection/ignore-pattern-set.md");
            verificationFiles = ("docs/verification/yamllint/file-selection/ignore-pattern-set.md");
            requirementFiles = ("docs/reqstream/yamllint/file-selection/ignore-pattern-set.yaml");
        }
    }
}
