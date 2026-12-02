package YamlLint_MappingKeyReader {
    private import SoftwareItemMetadata::*;

    part def MappingKeyReader {
        doc /* The mappings of the token view and the keys of their entries, which the rules for repeated and unordered keys share and a fix uses to move or remove an entry. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.YamlLint/Rules/MappingKeyReader.cs",
                "src/DemaConsulting.YamlLint/Rules/MappingKeys.cs",
                "src/DemaConsulting.YamlLint/Rules/MappingKeyEntry.cs"
            );
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/MappingKeyReaderTests.cs");
            designFiles = ("docs/design/yamllint/rules/mapping-key-reader.md");
            verificationFiles = ("docs/verification/yamllint/rules/mapping-key-reader.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/mapping-key-reader.yaml");
        }
    }

    // The reader follows the kinds, values, and positions of the tokens
    dependency MappingKeyReader to YamlLint_TokenStream::TokenStream;
}
