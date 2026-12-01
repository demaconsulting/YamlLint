package YamlLint_UnifiedDiff {
    private import SoftwareItemMetadata::*;

    part def UnifiedDiff {
        doc /* Creates the unified diff of two texts, which a dry run of fixing shows instead of writing the file. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint/Fixing/UnifiedDiff.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Fixing/UnifiedDiffTests.cs");
            designFiles = ("docs/design/yamllint/fixing/unified-diff.md");
            verificationFiles = ("docs/verification/yamllint/fixing/unified-diff.md");
            requirementFiles = ("docs/reqstream/yamllint/fixing/unified-diff.yaml");
        }
    }
}
