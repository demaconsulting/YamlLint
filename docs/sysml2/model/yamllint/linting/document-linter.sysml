package YamlLint_DocumentLinter {
    private import SoftwareItemMetadata::*;

    part def DocumentLinter {
        doc /* Checks one document with the configured rules, applying the syntax problem, levels, rule ignores, and directives, and orders the problems. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.YamlLint/Linting/DocumentLinter.cs",
                "src/DemaConsulting.YamlLint/Linting/ConfiguredRule.cs",
                "src/DemaConsulting.YamlLint/Linting/DocumentAnalysis.cs",
                "src/DemaConsulting.YamlLint/Linting/PlannedFix.cs"
            );
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Linting/DocumentLinterTests.cs");
            designFiles = ("docs/design/yamllint/linting/document-linter.md");
            verificationFiles = ("docs/verification/yamllint/linting/document-linter.md");
            requirementFiles = ("docs/reqstream/yamllint/linting/document-linter.yaml");
        }
    }

    // The syntax problem comes from the syntax checker
    dependency DocumentLinter to YamlLint_SyntaxChecker::SyntaxChecker;
    // The suppressions come from the directive map
    dependency DocumentLinter to YamlLint_DirectiveMap::DirectiveMap;
    // The rules are created through the catalog
    dependency DocumentLinter to YamlLint_RuleCatalog::RuleCatalog;
    // The rules check the line view of the document
    dependency DocumentLinter to YamlLint_SourceDocument::SourceDocument;
    // A rule that can fix its findings gives the edits together with each finding, and the problem is marked fixable, or fixable only with the unsafe fixes
    dependency DocumentLinter to YamlLint_FixableRule::FixableRule;
    // The per-rule ignore patterns are matched with the pattern set
    dependency DocumentLinter to YamlLint_IgnorePatternSet::IgnorePatternSet;
    // The settings say which rules to run and at which level
    dependency DocumentLinter to YamlLint_SettingsModel::SettingsModel;
}
