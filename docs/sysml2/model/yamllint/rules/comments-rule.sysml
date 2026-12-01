package YamlLint_CommentsRule {
    private import SoftwareItemMetadata::*;

    part def CommentsRule {
        doc /* The comments rule: requires a space after the number signs of a comment and spaces between content and a comment that follows it. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint/Rules/CommentsRule.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/CommentsRuleTests.cs");
            designFiles = ("docs/design/yamllint/rules/comments-rule.md");
            verificationFiles = ("docs/verification/yamllint/rules/comments-rule.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/comments-rule.yaml");
        }
    }

    // The rule reads its options through the option reader
    dependency CommentsRule to YamlLint_RuleOptions::RuleOptions;
    // The rule checks the comments of the document, which the document provides
    dependency CommentsRule to YamlLint_SourceDocument::SourceDocument;
    // The rule reads the comments and the tokens before them
    dependency CommentsRule to YamlLint_TokenStream::TokenStream;
    // The rule names the limit that switches the spacing check off
    dependency CommentsRule to YamlLint_TokenSpacing::TokenSpacing;
    // The fix is built with the fixable rule contract
    dependency CommentsRule to YamlLint_FixableRule::FixableRule;
}
