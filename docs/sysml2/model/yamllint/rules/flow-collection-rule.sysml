package YamlLint_FlowCollectionRule {
    private import SoftwareItemMetadata::*;

    part def FlowCollectionRule {
        doc /* The shared implementation of the braces and brackets rules: it forbids flow collections, by option, and limits the spaces just inside their opening and closing tokens. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.YamlLint/Rules/FlowCollectionRule.cs",
                "src/DemaConsulting.YamlLint/Rules/FlowCollectionOptions.cs"
            );
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/FlowCollectionRuleTests.cs");
            designFiles = ("docs/design/yamllint/rules/flow-collection-rule.md");
            verificationFiles = ("docs/verification/yamllint/rules/flow-collection-rule.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/flow-collection-rule.yaml");
        }
    }

    // The rule reads its options, including the forbid option, through the option reader
    dependency FlowCollectionRule to YamlLint_RuleOptions::RuleOptions;
    // The rule checks the tokens of the document, which the document provides
    dependency FlowCollectionRule to YamlLint_SourceDocument::SourceDocument;
    // The rule reads the kinds and positions of the tokens
    dependency FlowCollectionRule to YamlLint_TokenStream::TokenStream;
    // The rule measures the spaces between two tokens
    dependency FlowCollectionRule to YamlLint_TokenSpacing::TokenSpacing;
    // The fix is built with the fixable rule contract
    dependency FlowCollectionRule to YamlLint_FixableRule::FixableRule;
}
