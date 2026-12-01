package YamlLint_FloatValuesRule {
    private import SoftwareItemMetadata::*;

    part def FloatValuesRule {
        doc /* The float-values rule: limits the forms of floating-point numbers, with options for a missing digit before the point, scientific notation, not-a-number values, and infinite values. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint/Rules/FloatValuesRule.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/FloatValuesRuleTests.cs");
            designFiles = ("docs/design/yamllint/rules/float-values-rule.md");
            verificationFiles = ("docs/verification/yamllint/rules/float-values-rule.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/float-values-rule.yaml");
        }
    }

    // The rule reads its options through the option reader
    dependency FloatValuesRule to YamlLint_RuleOptions::RuleOptions;
    // The rule checks the document that it is given
    dependency FloatValuesRule to YamlLint_SourceDocument::SourceDocument;
    // The rule reads the plain scalars of the document with their context
    dependency FloatValuesRule to YamlLint_PlainScalarScanner::PlainScalarScanner;
}
