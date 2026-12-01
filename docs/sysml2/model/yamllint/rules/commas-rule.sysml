package YamlLint_CommasRule {
    private import SoftwareItemMetadata::*;

    part def CommasRule {
        doc /* The commas rule: limits the spaces before and after the commas of flow collections. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint/Rules/CommasRule.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/CommasRuleTests.cs");
            designFiles = ("docs/design/yamllint/rules/commas-rule.md");
            verificationFiles = ("docs/verification/yamllint/rules/commas-rule.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/commas-rule.yaml");
        }
    }

    // The rule reads its options through the option reader
    dependency CommasRule to YamlLint_RuleOptions::RuleOptions;
    // The rule checks the tokens of the document, which the document provides
    dependency CommasRule to YamlLint_SourceDocument::SourceDocument;
    // The rule reads the kinds and positions of the tokens
    dependency CommasRule to YamlLint_TokenStream::TokenStream;
    // The rule measures the spaces between two tokens
    dependency CommasRule to YamlLint_TokenSpacing::TokenSpacing;
    // The fix is built with the fixable rule contract
    dependency CommasRule to YamlLint_FixableRule::FixableRule;
}
