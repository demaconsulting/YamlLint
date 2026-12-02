package YamlLint_IndentationRule {
    private import SoftwareItemMetadata::*;

    part def IndentationRule {
        doc /* The indentation rule: requires the lines of block and flow collections to be indented consistently, and gives the expected indentation of every line, and fixes the indentation of the lines. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint/Rules/IndentationRule.cs", "src/DemaConsulting.YamlLint/Rules/IndentationLineMover.cs", "src/DemaConsulting.YamlLint/Rules/IndentationShifts.cs", "src/DemaConsulting.YamlLint/Rules/BlockScalarLines.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/IndentationRuleTests.cs");
            designFiles = ("docs/design/yamllint/rules/indentation-rule.md");
            verificationFiles = ("docs/verification/yamllint/rules/indentation-rule.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/indentation-rule.yaml");
        }
    }

    // The rule reads its options through the option reader
    dependency IndentationRule to YamlLint_RuleOptions::RuleOptions;
    // The rule checks the tokens and the text of the document, which the document provides
    dependency IndentationRule to YamlLint_SourceDocument::SourceDocument;
    // The rule reads the kinds and positions of the tokens
    dependency IndentationRule to YamlLint_TokenStream::TokenStream;
    // The rule is a fixable rule: it yields its fixes as edits through the fixable rule contract
    dependency IndentationRule to YamlLint_FixableRule::FixableRule;
}
