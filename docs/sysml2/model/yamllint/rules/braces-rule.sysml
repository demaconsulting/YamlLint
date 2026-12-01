package YamlLint_BracesRule {
    private import SoftwareItemMetadata::*;

    part def BracesRule {
        doc /* The braces rule: forbids flow mappings, or limits the spaces inside their braces. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint/Rules/BracesRule.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/BracesRuleTests.cs");
            designFiles = ("docs/design/yamllint/rules/braces-rule.md");
            verificationFiles = ("docs/verification/yamllint/rules/braces-rule.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/braces-rule.yaml");
        }
    }

    // The rule is the flow collection rule for flow mappings
    dependency BracesRule to YamlLint_FlowCollectionRule::FlowCollectionRule;
    // The rule names the kinds of the opening and closing tokens
    dependency BracesRule to YamlLint_TokenStream::TokenStream;
}
