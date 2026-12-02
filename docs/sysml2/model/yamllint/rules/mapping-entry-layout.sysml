package YamlLint_MappingEntryLayout {
    private import SoftwareItemMetadata::*;

    part def MappingEntryLayout {
        doc /* The text that each entry of a mapping occupies, and the edits that remove or reorder entries with their comments, for the fixes of the rules for repeated and unordered keys. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.YamlLint/Rules/MappingEntryLayout.cs",
                "src/DemaConsulting.YamlLint/Rules/MappingLayout.cs",
                "src/DemaConsulting.YamlLint/Rules/EntryLayout.cs"
            );
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/MappingEntryLayoutTests.cs");
            designFiles = ("docs/design/yamllint/rules/mapping-entry-layout.md");
            verificationFiles = ("docs/verification/yamllint/rules/mapping-entry-layout.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/mapping-entry-layout.yaml");
        }
    }

    // The layout is built from the mappings and entries that the reader found
    dependency MappingEntryLayout to YamlLint_MappingKeyReader::MappingKeyReader;
    // The layout reads the text, the lines, and the token positions of the document
    dependency MappingEntryLayout to YamlLint_SourceDocument::SourceDocument;
}
