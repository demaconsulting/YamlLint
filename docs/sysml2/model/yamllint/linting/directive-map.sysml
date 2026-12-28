package YamlLint_DirectiveMap {
    private import SoftwareItemMetadata::*;

    part def DirectiveMap {
        doc /* Finds the yamllint directive comments of a document and tells which rules are disabled on which lines. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint/Linting/DirectiveMap.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Linting/DirectiveMapTests.cs");
            designFiles = ("docs/design/yamllint/linting/directive-map.md");
            verificationFiles = ("docs/verification/yamllint/linting/directive-map.md");
            requirementFiles = ("docs/reqstream/yamllint/linting/directive-map.yaml");
        }
    }

    // The comments are found in the text between the tokens of the SharpYaml scanner, so that only real comments count
    dependency DirectiveMap to OtsDependencies::SharpYaml;
    // Which exceptions of the YAML library are failures of the text is decided in one place
    dependency DirectiveMap to YamlLint_TokenStream::TokenStream;
    // The lines of the document hold the text of each comment
    dependency DirectiveMap to YamlLint_SourceDocument::SourceDocument;
    // A directive without a rule list applies to every rule of the catalog
    dependency DirectiveMap to YamlLint_RuleCatalog::RuleCatalog;
}
