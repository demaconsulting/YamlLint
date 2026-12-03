package YamlLint_DataSnapshot {
    private import SoftwareItemMetadata::*;

    part def DataSnapshot {
        doc /* Reads the data that a YAML text loads to and compares the data of two texts: the parse-equivalence check that guards every fixing pass. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint/Fixing/DataSnapshot.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Fixing/DataSnapshotTests.cs");
            designFiles = ("docs/design/yamllint/fixing/data-snapshot.md");
            verificationFiles = ("docs/verification/yamllint/fixing/data-snapshot.md");
            requirementFiles = ("docs/reqstream/yamllint/fixing/data-snapshot.yaml");
        }
    }

    // The data is read from the events of the YamlDotNet parser
    dependency DataSnapshot to OtsDependencies::YamlDotNet;
    // Which exceptions of the YAML library are failures of the text is decided in one place
    dependency DataSnapshot to YamlLint_TokenStream::TokenStream;
    // A plain scalar is compared by the value that a YAML 1.1 loader gives it and by the value of the YAML 1.2 core schema
    dependency DataSnapshot to YamlLint_ScalarResolver::ScalarResolver;
    // A rule declares the differences of the data that its fixes may cause
    dependency DataSnapshot to YamlLint_FixableRule::FixableRule;
}
