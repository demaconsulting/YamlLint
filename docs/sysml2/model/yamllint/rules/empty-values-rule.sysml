package YamlLint_EmptyValuesRule {
    private import SoftwareItemMetadata::*;

    part def EmptyValuesRule {
        doc /* The empty-values rule: forbids mapping values and sequence entries that have no content, in block mappings, flow mappings, and block sequences, by option. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint/Rules/EmptyValuesRule.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/EmptyValuesRuleTests.cs");
            designFiles = ("docs/design/yamllint/rules/empty-values-rule.md");
            verificationFiles = ("docs/verification/yamllint/rules/empty-values-rule.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/empty-values-rule.yaml");
        }
    }

    // The rule reads its options through the option reader
    dependency EmptyValuesRule to YamlLint_RuleOptions::RuleOptions;
    // The rule checks the tokens of the document, which the document provides
    dependency EmptyValuesRule to YamlLint_SourceDocument::SourceDocument;
    // The rule reads the kinds and positions of the tokens
    dependency EmptyValuesRule to YamlLint_TokenStream::TokenStream;
}
