package YamlLint_FixableRule {
    private import SoftwareItemMetadata::*;

    part def FixableRule {
        doc /* The contract that lets a rule fix the problems it reports: the fix as a finding with its edits, the text edit, the document context, the phase, the safety, and the data relaxation of the fixes, and the fixability of a rule. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.YamlLint/Rules/IFixableRule.cs",
                "src/DemaConsulting.YamlLint/Rules/RuleFix.cs",
                "src/DemaConsulting.YamlLint/Rules/TextEdit.cs",
                "src/DemaConsulting.YamlLint/Rules/FixContext.cs",
                "src/DemaConsulting.YamlLint/Rules/FixPhase.cs",
                "src/DemaConsulting.YamlLint/Rules/FixSafety.cs",
                "src/DemaConsulting.YamlLint/Rules/DataRelaxation.cs",
                "src/DemaConsulting.YamlLint/Rules/RuleFixability.cs"
            );
            testFiles = (
                "test/DemaConsulting.YamlLint.Tests/Rules/RuleFixTests.cs",
                "test/DemaConsulting.YamlLint.Tests/Rules/TextEditTests.cs",
                "test/DemaConsulting.YamlLint.Tests/Rules/FixContextTests.cs",
                "test/DemaConsulting.YamlLint.Tests/TestSupport/RuleFixing.cs"
            );
            designFiles = ("docs/design/yamllint/rules/fixable-rule.md");
            verificationFiles = ("docs/verification/yamllint/rules/fixable-rule.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/fixable-rule.yaml");
        }
    }

    // The contract extends the rule contract and takes the document that the rule analyzes
    dependency FixableRule to YamlLint_RuleCatalog::RuleCatalog;
    // The context is created from the line view of the document, and the edits refer to its text
    dependency FixableRule to YamlLint_SourceDocument::SourceDocument;
}
