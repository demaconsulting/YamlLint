package YamlLint_DocumentEndRule {
    private import SoftwareItemMetadata::*;

    part def DocumentEndRule {
        doc /* The document-end rule: a document must end with the marker ..., or, with the option turned off, must not. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint/Rules/DocumentEndRule.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/DocumentEndRuleTests.cs");
            designFiles = ("docs/design/yamllint/rules/document-end-rule.md");
            verificationFiles = ("docs/verification/yamllint/rules/document-end-rule.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/document-end-rule.yaml");
        }
    }

    // The rule reads its boolean option through the option reader
    dependency DocumentEndRule to YamlLint_RuleOptions::RuleOptions;
    // The rule checks the tokens of the document and counts its line feeds, which the document provides
    dependency DocumentEndRule to YamlLint_SourceDocument::SourceDocument;
    // The rule reads the kinds and positions of the tokens
    dependency DocumentEndRule to YamlLint_TokenStream::TokenStream;
    // The fix is built with the fixable rule contract, and a forbidden marker is removed with the shared edit
    dependency DocumentEndRule to YamlLint_FixableRule::FixableRule;
    dependency DocumentEndRule to YamlLint_FixEdits::FixEdits;
}
