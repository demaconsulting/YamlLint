package YamlLint_TruthyRule {
    private import SoftwareItemMetadata::*;

    part def TruthyRule {
        doc /* The truthy rule: forbids plain words such as yes, no, on, and off that YAML loaders read as booleans, other than the allowed ones. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint/Rules/TruthyRule.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/TruthyRuleTests.cs");
            designFiles = ("docs/design/yamllint/rules/truthy-rule.md");
            verificationFiles = ("docs/verification/yamllint/rules/truthy-rule.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/truthy-rule.yaml");
        }
    }

    // The rule reads its options through the option reader
    dependency TruthyRule to YamlLint_RuleOptions::RuleOptions;
    // The rule checks the document that it is given
    dependency TruthyRule to YamlLint_SourceDocument::SourceDocument;
    // The rule reads the plain scalars of the document with their context
    dependency TruthyRule to YamlLint_PlainScalarScanner::PlainScalarScanner;
}
