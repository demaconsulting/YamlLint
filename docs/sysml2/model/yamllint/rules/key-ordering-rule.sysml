package YamlLint_KeyOrderingRule {
    private import SoftwareItemMetadata::*;

    part def KeyOrderingRule {
        doc /* The key-ordering rule: requires the keys of every mapping to be in alphabetical order. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.YamlLint/Rules/KeyOrderingRule.cs",
                "src/DemaConsulting.YamlLint/Rules/KeyOrderViolation.cs"
            );
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/KeyOrderingRuleTests.cs");
            designFiles = ("docs/design/yamllint/rules/key-ordering-rule.md");
            verificationFiles = ("docs/verification/yamllint/rules/key-ordering-rule.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/key-ordering-rule.yaml");
        }
    }

    // The rule reads its option and the patterns of the ignored keys through the option reader
    dependency KeyOrderingRule to YamlLint_RuleOptions::RuleOptions;
    // The rule checks the tokens of the document, which the document provides
    dependency KeyOrderingRule to YamlLint_SourceDocument::SourceDocument;
    // The rule reports the positions of the key scalars
    dependency KeyOrderingRule to YamlLint_TokenStream::TokenStream;
    // The rule compares the keys that the reader lists for each mapping
    dependency KeyOrderingRule to YamlLint_MappingKeyReader::MappingKeyReader;
}
