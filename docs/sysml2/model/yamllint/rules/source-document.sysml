package YamlLint_SourceDocument {
    private import SoftwareItemMetadata::*;

    part def SourceDocument {
        doc /* The line and terminator view of a document that the line-based rules check. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.YamlLint/Rules/SourceDocument.cs",
                "src/DemaConsulting.YamlLint/Rules/SourceLine.cs"
            );
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/SourceDocumentTests.cs");
            designFiles = ("docs/design/yamllint/rules/source-document.md");
            verificationFiles = ("docs/verification/yamllint/rules/source-document.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/source-document.yaml");
        }
    }
}
