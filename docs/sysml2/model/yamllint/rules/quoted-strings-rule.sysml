package YamlLint_QuotedStringsRule {
    private import SoftwareItemMetadata::*;

    part def QuotedStringsRule {
        doc /* The quoted-strings rule: requires, forbids, or limits the quotes around string values and keys. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.YamlLint/Rules/QuotedStringsRule.cs",
                "src/DemaConsulting.YamlLint/Rules/QuotingDecision.cs",
                "src/DemaConsulting.YamlLint/Rules/QuotingIssue.cs"
            );
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/QuotedStringsRuleTests.cs");
            designFiles = ("docs/design/yamllint/rules/quoted-strings-rule.md");
            verificationFiles = ("docs/verification/yamllint/rules/quoted-strings-rule.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/quoted-strings-rule.yaml");
        }
    }

    // The rule reads its options and patterns through the option reader
    dependency QuotedStringsRule to YamlLint_RuleOptions::RuleOptions;
    // The rule checks the tokens of the document, which the document provides
    dependency QuotedStringsRule to YamlLint_SourceDocument::SourceDocument;
    // The rule reads the kinds, styles, values, and positions of the tokens
    dependency QuotedStringsRule to YamlLint_TokenStream::TokenStream;
    // The rule decides whether the quotes of a string are needed
    dependency QuotedStringsRule to YamlLint_ScalarQuoting::ScalarQuoting;
    // The rule keeps the quotes of a string whose plain spelling is another type under YAML 1.2
    dependency QuotedStringsRule to YamlLint_ScalarResolver::ScalarResolver;
}
