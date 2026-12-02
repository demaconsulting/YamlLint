package YamlLint_KeyDuplicatesRule {
    private import SoftwareItemMetadata::*;

    part def KeyDuplicatesRule {
        doc /* The key-duplicates rule: forbids a key that appears more than once in a mapping. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.YamlLint/Rules/KeyDuplicatesRule.cs",
                "src/DemaConsulting.YamlLint/Rules/KeyDuplicate.cs"
            );
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/KeyDuplicatesRuleTests.cs");
            designFiles = ("docs/design/yamllint/rules/key-duplicates-rule.md");
            verificationFiles = ("docs/verification/yamllint/rules/key-duplicates-rule.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/key-duplicates-rule.yaml");
        }
    }

    // The rule reads its option through the option reader
    dependency KeyDuplicatesRule to YamlLint_RuleOptions::RuleOptions;
    // The rule checks the tokens of the document, which the document provides
    dependency KeyDuplicatesRule to YamlLint_SourceDocument::SourceDocument;
    // The rule reports the positions of the key scalars
    dependency KeyDuplicatesRule to YamlLint_TokenStream::TokenStream;
    // The rule compares the keys that the reader lists for each mapping
    dependency KeyDuplicatesRule to YamlLint_MappingKeyReader::MappingKeyReader;
}
