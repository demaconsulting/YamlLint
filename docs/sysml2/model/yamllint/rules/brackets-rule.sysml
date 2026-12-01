package YamlLint_BracketsRule {
    private import SoftwareItemMetadata::*;

    part def BracketsRule {
        doc /* The brackets rule: forbids flow sequences, or limits the spaces inside their brackets. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint/Rules/BracketsRule.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/BracketsRuleTests.cs");
            designFiles = ("docs/design/yamllint/rules/brackets-rule.md");
            verificationFiles = ("docs/verification/yamllint/rules/brackets-rule.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/brackets-rule.yaml");
        }
    }

    // The rule is the flow collection rule for flow sequences
    dependency BracketsRule to YamlLint_FlowCollectionRule::FlowCollectionRule;
    // The rule names the kinds of the opening and closing tokens
    dependency BracketsRule to YamlLint_TokenStream::TokenStream;
}
