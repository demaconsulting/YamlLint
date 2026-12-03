package YamlLint_RuleCatalog {
    private import SoftwareItemMetadata::*;

    part def RuleCatalog {
        doc /* Catalog of the rule names that yamllint defines and the rules implemented, with the rule contract and rule creation from options. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.YamlLint/Rules/RuleCatalog.cs",
                "src/DemaConsulting.YamlLint/Rules/ILintRule.cs",
                "src/DemaConsulting.YamlLint/Rules/RuleFinding.cs",
                "src/DemaConsulting.YamlLint/Rules/RuleCreation.cs",
                "src/DemaConsulting.YamlLint/Rules/RuleDescriptor.cs"
            );
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/RuleCatalogTests.cs");
            designFiles = ("docs/design/yamllint/rules/rule-catalog.md");
            verificationFiles = ("docs/verification/yamllint/rules/rule-catalog.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/rule-catalog.yaml");
        }
    }

    // Rule creation carries option problems and reads options through the option reader
    dependency RuleCatalog to YamlLint_RuleOptions::RuleOptions;
    // The rule contract takes the document that the rules check
    dependency RuleCatalog to YamlLint_SourceDocument::SourceDocument;
    // The descriptor states the fixability and the safety of a rule, and a rule can implement the fixable rule contract
    dependency RuleCatalog to YamlLint_FixableRule::FixableRule;
    // The catalog lists and creates each implemented rule
    dependency RuleCatalog to YamlLint_TrailingSpacesRule::TrailingSpacesRule;
    dependency RuleCatalog to YamlLint_NewLineAtEndOfFileRule::NewLineAtEndOfFileRule;
    dependency RuleCatalog to YamlLint_NewLinesRule::NewLinesRule;
    dependency RuleCatalog to YamlLint_LineLengthRule::LineLengthRule;
    dependency RuleCatalog to YamlLint_EmptyLinesRule::EmptyLinesRule;
    dependency RuleCatalog to YamlLint_DocumentStartRule::DocumentStartRule;
    dependency RuleCatalog to YamlLint_DocumentEndRule::DocumentEndRule;
    dependency RuleCatalog to YamlLint_BracesRule::BracesRule;
    dependency RuleCatalog to YamlLint_BracketsRule::BracketsRule;
    dependency RuleCatalog to YamlLint_ColonsRule::ColonsRule;
    dependency RuleCatalog to YamlLint_CommasRule::CommasRule;
    dependency RuleCatalog to YamlLint_CommentsRule::CommentsRule;
    dependency RuleCatalog to YamlLint_CommentsIndentationRule::CommentsIndentationRule;
    dependency RuleCatalog to YamlLint_HyphensRule::HyphensRule;
    dependency RuleCatalog to YamlLint_IndentationRule::IndentationRule;
    dependency RuleCatalog to YamlLint_TruthyRule::TruthyRule;
    dependency RuleCatalog to YamlLint_OctalValuesRule::OctalValuesRule;
    dependency RuleCatalog to YamlLint_FloatValuesRule::FloatValuesRule;
    dependency RuleCatalog to YamlLint_EmptyValuesRule::EmptyValuesRule;
    dependency RuleCatalog to YamlLint_AnchorsRule::AnchorsRule;
    dependency RuleCatalog to YamlLint_KeyDuplicatesRule::KeyDuplicatesRule;
    dependency RuleCatalog to YamlLint_KeyOrderingRule::KeyOrderingRule;
    dependency RuleCatalog to YamlLint_QuotedStringsRule::QuotedStringsRule;
}
