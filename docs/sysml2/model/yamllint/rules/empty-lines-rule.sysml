package YamlLint_EmptyLinesRule {
    private import SoftwareItemMetadata::*;

    part def EmptyLinesRule {
        doc /* The empty-lines rule: a document must not contain too many consecutive blank lines. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint/Rules/EmptyLinesRule.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/EmptyLinesRuleTests.cs");
            designFiles = ("docs/design/yamllint/rules/empty-lines-rule.md");
            verificationFiles = ("docs/verification/yamllint/rules/empty-lines-rule.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/empty-lines-rule.yaml");
        }
    }

    // The rule reads and validates its options through the option reader
    dependency EmptyLinesRule to YamlLint_RuleOptions::RuleOptions;
    // The rule counts the blank lines of the document
    dependency EmptyLinesRule to YamlLint_SourceDocument::SourceDocument;
    // The fix is built with the fixable rule contract
    dependency EmptyLinesRule to YamlLint_FixableRule::FixableRule;
}
