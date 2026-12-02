package YamlLint_ColonsRule {
    private import SoftwareItemMetadata::*;

    part def ColonsRule {
        doc /* The colons rule: limits the spaces before and after the colon of a mapping and after the question mark of an explicit key. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint/Rules/ColonsRule.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/ColonsRuleTests.cs");
            designFiles = ("docs/design/yamllint/rules/colons-rule.md");
            verificationFiles = ("docs/verification/yamllint/rules/colons-rule.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/colons-rule.yaml");
        }
    }

    // The rule reads its options through the option reader
    dependency ColonsRule to YamlLint_RuleOptions::RuleOptions;
    // The rule checks the tokens of the document, which the document provides
    dependency ColonsRule to YamlLint_SourceDocument::SourceDocument;
    // The rule reads the kinds and positions of the tokens
    dependency ColonsRule to YamlLint_TokenStream::TokenStream;
    // The rule measures the spaces between two tokens
    dependency ColonsRule to YamlLint_TokenSpacing::TokenSpacing;
    // The fix is built with the fixable rule contract, and the lines of a block move with a shortened gap
    dependency ColonsRule to YamlLint_FixableRule::FixableRule;
    dependency ColonsRule to YamlLint_FixEdits::FixEdits;
}
