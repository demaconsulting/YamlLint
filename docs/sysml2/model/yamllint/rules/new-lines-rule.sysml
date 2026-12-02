package YamlLint_NewLinesRule {
    private import SoftwareItemMetadata::*;

    part def NewLinesRule {
        doc /* The new-lines rule: every line must end with the line terminator that the type option names. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint/Rules/NewLinesRule.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/NewLinesRuleTests.cs");
            designFiles = ("docs/design/yamllint/rules/new-lines-rule.md");
            verificationFiles = ("docs/verification/yamllint/rules/new-lines-rule.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/new-lines-rule.yaml");
        }
    }

    // The rule reads and validates the type option through the option reader
    dependency NewLinesRule to YamlLint_RuleOptions::RuleOptions;
    // The rule compares the terminators of the lines of the document
    dependency NewLinesRule to YamlLint_SourceDocument::SourceDocument;
    // The fix is built with the fixable rule contract
    dependency NewLinesRule to YamlLint_FixableRule::FixableRule;
}
