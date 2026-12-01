package YamlLint_TrailingSpacesRule {
    private import SoftwareItemMetadata::*;

    part def TrailingSpacesRule {
        doc /* The trailing-spaces rule: a line must not end with spaces or tabs. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint/Rules/TrailingSpacesRule.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/TrailingSpacesRuleTests.cs");
            designFiles = ("docs/design/yamllint/rules/trailing-spaces-rule.md");
            verificationFiles = ("docs/verification/yamllint/rules/trailing-spaces-rule.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/trailing-spaces-rule.yaml");
        }
    }

    // The rule rejects any option through the option reader
    dependency TrailingSpacesRule to YamlLint_RuleOptions::RuleOptions;
    // The rule checks the lines of the document
    dependency TrailingSpacesRule to YamlLint_SourceDocument::SourceDocument;
}
