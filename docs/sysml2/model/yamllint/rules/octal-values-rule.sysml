package YamlLint_OctalValuesRule {
    private import SoftwareItemMetadata::*;

    part def OctalValuesRule {
        doc /* The octal-values rule: forbids plain numbers that start with 0 or 0o and that YAML loaders may read as octal numbers. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint/Rules/OctalValuesRule.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/OctalValuesRuleTests.cs");
            designFiles = ("docs/design/yamllint/rules/octal-values-rule.md");
            verificationFiles = ("docs/verification/yamllint/rules/octal-values-rule.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/octal-values-rule.yaml");
        }
    }

    // The rule reads its options through the option reader
    dependency OctalValuesRule to YamlLint_RuleOptions::RuleOptions;
    // The rule checks the document that it is given
    dependency OctalValuesRule to YamlLint_SourceDocument::SourceDocument;
    // The rule reads the plain scalars of the document with their context
    dependency OctalValuesRule to YamlLint_PlainScalarScanner::PlainScalarScanner;
}
