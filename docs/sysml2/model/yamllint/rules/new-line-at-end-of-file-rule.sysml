package YamlLint_NewLineAtEndOfFileRule {
    private import SoftwareItemMetadata::*;

    part def NewLineAtEndOfFileRule {
        doc /* The new-line-at-end-of-file rule: a non-empty file must end with a line terminator. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint/Rules/NewLineAtEndOfFileRule.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/NewLineAtEndOfFileRuleTests.cs");
            designFiles = ("docs/design/yamllint/rules/new-line-at-end-of-file-rule.md");
            verificationFiles = ("docs/verification/yamllint/rules/new-line-at-end-of-file-rule.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/new-line-at-end-of-file-rule.yaml");
        }
    }

    // The rule rejects any option through the option reader
    dependency NewLineAtEndOfFileRule to YamlLint_RuleOptions::RuleOptions;
    // The rule checks the terminator of the last line of the document
    dependency NewLineAtEndOfFileRule to YamlLint_SourceDocument::SourceDocument;
    // The fix is built with the fixable rule contract
    dependency NewLineAtEndOfFileRule to YamlLint_FixableRule::FixableRule;
}
