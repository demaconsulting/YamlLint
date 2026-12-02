package YamlLint_DocumentStartRule {
    private import SoftwareItemMetadata::*;

    part def DocumentStartRule {
        doc /* The document-start rule: a document must start with the marker ---, or, with the option turned off, must not. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint/Rules/DocumentStartRule.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/DocumentStartRuleTests.cs");
            designFiles = ("docs/design/yamllint/rules/document-start-rule.md");
            verificationFiles = ("docs/verification/yamllint/rules/document-start-rule.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/document-start-rule.yaml");
        }
    }

    // The rule reads its boolean option through the option reader
    dependency DocumentStartRule to YamlLint_RuleOptions::RuleOptions;
    // The rule checks the tokens of the document, which the document provides
    dependency DocumentStartRule to YamlLint_SourceDocument::SourceDocument;
    // The rule reads the kinds and positions of the tokens
    dependency DocumentStartRule to YamlLint_TokenStream::TokenStream;
    // The fix is built with the fixable rule contract, and a forbidden marker is removed with the shared edit
    dependency DocumentStartRule to YamlLint_FixableRule::FixableRule;
    dependency DocumentStartRule to YamlLint_FixEdits::FixEdits;
}
