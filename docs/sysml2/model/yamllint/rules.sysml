package YamlLint_RulesSubsystem {
    public import YamlLint_RuleCatalog::*;
    public import YamlLint_RuleOptions::*;
    public import YamlLint_SourceDocument::*;
    public import YamlLint_TokenStream::*;
    public import YamlLint_PyYamlStrictness::*;
    public import YamlLint_TrailingSpacesRule::*;
    public import YamlLint_NewLineAtEndOfFileRule::*;
    public import YamlLint_NewLinesRule::*;
    public import YamlLint_LineLengthRule::*;
    public import YamlLint_EmptyLinesRule::*;
    public import YamlLint_DocumentStartRule::*;
    public import YamlLint_DocumentEndRule::*;
    public import YamlLint_TokenSpacing::*;
    public import YamlLint_FlowCollectionRule::*;
    public import YamlLint_BracesRule::*;
    public import YamlLint_BracketsRule::*;
    public import YamlLint_CommentsRule::*;
    public import YamlLint_CommentsIndentationRule::*;
    public import YamlLint_ColonsRule::*;
    public import YamlLint_CommasRule::*;
    public import YamlLint_HyphensRule::*;
    public import YamlLint_FixableRule::*;
    public import YamlLint_FixEdits::*;
    public import YamlLint_ScalarResolver::*;
    public import YamlLint_LineWrapper::*;
    public import YamlLint_IndentationRule::*;
    public import YamlLint_PlainScalarScanner::*;
    public import YamlLint_TruthyRule::*;
    public import YamlLint_OctalValuesRule::*;
    public import YamlLint_FloatValuesRule::*;
    public import YamlLint_EmptyValuesRule::*;
    public import YamlLint_MappingKeyReader::*;
    public import YamlLint_MappingEntryLayout::*;
    public import YamlLint_ScalarQuoting::*;
    public import YamlLint_AnchorsRule::*;
    public import YamlLint_KeyDuplicatesRule::*;
    public import YamlLint_KeyOrderingRule::*;
    public import YamlLint_QuotedStringsRule::*;
    private import SoftwareItemMetadata::*;

    part def RulesSubsystem {
        doc /* The lint rule contract and catalog, the typed rule options, the line and token views of a document that rules check, the contract that lets a rule fix its findings with the helpers that fixes share, and the implemented rules. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/RulesSubsystemTests.cs");
            designFiles = ("docs/design/yamllint/rules.md");
            verificationFiles = ("docs/verification/yamllint/rules.md");
            requirementFiles = ("docs/reqstream/yamllint/rules.yaml");
        }

        part ruleCatalog : RuleCatalog;
        part ruleOptions : RuleOptions;
        part sourceDocument : SourceDocument;
        part tokenStream : TokenStream;
        part pyYamlStrictness : PyYamlStrictness;
        part trailingSpacesRule : TrailingSpacesRule;
        part newLineAtEndOfFileRule : NewLineAtEndOfFileRule;
        part newLinesRule : NewLinesRule;
        part lineLengthRule : LineLengthRule;
        part emptyLinesRule : EmptyLinesRule;
        part documentStartRule : DocumentStartRule;
        part documentEndRule : DocumentEndRule;
        part tokenSpacing : TokenSpacing;
        part flowCollectionRule : FlowCollectionRule;
        part bracesRule : BracesRule;
        part bracketsRule : BracketsRule;
        part commentsRule : CommentsRule;
        part commentsIndentationRule : CommentsIndentationRule;
        part colonsRule : ColonsRule;
        part commasRule : CommasRule;
        part hyphensRule : HyphensRule;
        part fixableRule : FixableRule;
        part fixEdits : FixEdits;
        part scalarResolver : ScalarResolver;
        part lineWrapper : LineWrapper;
        part indentationRule : IndentationRule;
        part plainScalarScanner : PlainScalarScanner;
        part truthyRule : TruthyRule;
        part octalValuesRule : OctalValuesRule;
        part floatValuesRule : FloatValuesRule;
        part emptyValuesRule : EmptyValuesRule;
        part mappingKeyReader : MappingKeyReader;
        part mappingEntryLayout : MappingEntryLayout;
        part scalarQuoting : ScalarQuoting;
        part anchorsRule : AnchorsRule;
        part keyDuplicatesRule : KeyDuplicatesRule;
        part keyOrderingRule : KeyOrderingRule;
        part quotedStringsRule : QuotedStringsRule;
    }
}
