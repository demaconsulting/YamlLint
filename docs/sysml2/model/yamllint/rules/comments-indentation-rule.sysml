package YamlLint_CommentsIndentationRule {
    private import SoftwareItemMetadata::*;

    part def CommentsIndentationRule {
        doc /* The comments-indentation rule: requires a comment on a line of its own to be indented like the content around it. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint/Rules/CommentsIndentationRule.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/CommentsIndentationRuleTests.cs");
            designFiles = ("docs/design/yamllint/rules/comments-indentation-rule.md");
            verificationFiles = ("docs/verification/yamllint/rules/comments-indentation-rule.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/comments-indentation-rule.yaml");
        }
    }

    // The rule reads its options through the option reader, and has none
    dependency CommentsIndentationRule to YamlLint_RuleOptions::RuleOptions;
    // The rule reads the lines of the document to measure indentation
    dependency CommentsIndentationRule to YamlLint_SourceDocument::SourceDocument;
    // The rule reads the comments and the tokens around them
    dependency CommentsIndentationRule to YamlLint_TokenStream::TokenStream;
    // The fix is built with the fixable rule contract
    dependency CommentsIndentationRule to YamlLint_FixableRule::FixableRule;
}
