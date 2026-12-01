package YamlLint_RulesSubsystem {
    public import YamlLint_RuleCatalog::*;
    public import YamlLint_RuleOptions::*;
    public import YamlLint_SourceDocument::*;
    public import YamlLint_TrailingSpacesRule::*;
    public import YamlLint_NewLineAtEndOfFileRule::*;
    public import YamlLint_NewLinesRule::*;
    public import YamlLint_LineLengthRule::*;
    public import YamlLint_EmptyLinesRule::*;
    private import SoftwareItemMetadata::*;

    part def RulesSubsystem {
        doc /* The lint rule contract and catalog, the typed rule options, the line view of a document that line-based rules check, and the implemented rules. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/RulesSubsystemTests.cs");
            designFiles = ("docs/design/yamllint/rules.md");
            verificationFiles = ("docs/verification/yamllint/rules.md");
            requirementFiles = ("docs/reqstream/yamllint/rules.yaml");
        }

        part ruleCatalog : RuleCatalog;
        part ruleOptions : RuleOptions;
        part sourceDocument : SourceDocument;
        part trailingSpacesRule : TrailingSpacesRule;
        part newLineAtEndOfFileRule : NewLineAtEndOfFileRule;
        part newLinesRule : NewLinesRule;
        part lineLengthRule : LineLengthRule;
        part emptyLinesRule : EmptyLinesRule;
    }
}
