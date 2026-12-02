package YamlLint_AnchorsRule {
    private import SoftwareItemMetadata::*;

    part def AnchorsRule {
        doc /* The anchors rule: reports aliases of undeclared anchors, repeated anchors, and unused anchors, with the map of anchors and aliases. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.YamlLint/Rules/AnchorsRule.cs",
                "src/DemaConsulting.YamlLint/Rules/AnchorMap.cs",
                "src/DemaConsulting.YamlLint/Rules/AnchorDeclaration.cs",
                "src/DemaConsulting.YamlLint/Rules/AliasReference.cs"
            );
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/AnchorsRuleTests.cs");
            designFiles = ("docs/design/yamllint/rules/anchors-rule.md");
            verificationFiles = ("docs/verification/yamllint/rules/anchors-rule.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/anchors-rule.yaml");
        }
    }

    // The rule reads its options through the option reader
    dependency AnchorsRule to YamlLint_RuleOptions::RuleOptions;
    // The rule checks the tokens of the document, which the document provides
    dependency AnchorsRule to YamlLint_SourceDocument::SourceDocument;
    // The rule reads the names and positions of the anchor, alias, and document tokens
    dependency AnchorsRule to YamlLint_TokenStream::TokenStream;
}
