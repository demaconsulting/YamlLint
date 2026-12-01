package YamlLint_LineLengthRule {
    private import SoftwareItemMetadata::*;

    part def LineLengthRule {
        doc /* The line-length rule: a line must not be longer than a limit, with exceptions for words that cannot be broken. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.YamlLint/Rules/LineLengthRule.cs",
                "src/DemaConsulting.YamlLint/Rules/InlineMappingScanner.cs"
            );
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/LineLengthRuleTests.cs");
            designFiles = ("docs/design/yamllint/rules/line-length-rule.md");
            verificationFiles = ("docs/verification/yamllint/rules/line-length-rule.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/line-length-rule.yaml");
        }
    }

    // The rule reads and validates its options through the option reader
    dependency LineLengthRule to YamlLint_RuleOptions::RuleOptions;
    // The rule measures the lines of the document
    dependency LineLengthRule to YamlLint_SourceDocument::SourceDocument;
    // The fix is built with the fixable rule contract
    dependency LineLengthRule to YamlLint_FixableRule::FixableRule;
    // A long line is shortened by the wrapping policy
    dependency LineLengthRule to YamlLint_LineWrapper::LineWrapper;
}
