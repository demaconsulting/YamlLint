package YamlLint_RulesSubsystem {
    public import YamlLint_RuleCatalog::*;
    public import YamlLint_RuleOptions::*;
    public import YamlLint_SourceDocument::*;
    private import SoftwareItemMetadata::*;

    part def RulesSubsystem {
        doc /* The lint rule contract and catalog, the typed rule options, and the line view of a document that line-based rules check. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/RulesSubsystemTests.cs");
            designFiles = ("docs/design/yamllint/rules.md");
            verificationFiles = ("docs/verification/yamllint/rules.md");
            requirementFiles = ("docs/reqstream/yamllint/rules.yaml");
        }

        part ruleCatalog : RuleCatalog;
        part ruleOptions : RuleOptions;
        part sourceDocument : SourceDocument;
    }
}
