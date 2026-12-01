package YamlLint_HyphensRule {
    private import SoftwareItemMetadata::*;

    part def HyphensRule {
        doc /* The hyphens rule: limits the spaces after the hyphen of a block sequence entry. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint/Rules/HyphensRule.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/HyphensRuleTests.cs");
            designFiles = ("docs/design/yamllint/rules/hyphens-rule.md");
            verificationFiles = ("docs/verification/yamllint/rules/hyphens-rule.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/hyphens-rule.yaml");
        }
    }

    // The rule reads its options through the option reader
    dependency HyphensRule to YamlLint_RuleOptions::RuleOptions;
    // The rule checks the tokens of the document, which the document provides
    dependency HyphensRule to YamlLint_SourceDocument::SourceDocument;
    // The rule reads the kinds and positions of the tokens
    dependency HyphensRule to YamlLint_TokenStream::TokenStream;
    // The rule measures the spaces between two tokens
    dependency HyphensRule to YamlLint_TokenSpacing::TokenSpacing;
}
