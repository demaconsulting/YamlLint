package YamlLint_PlainScalarScanner {
    private import SoftwareItemMetadata::*;

    part def PlainScalarScanner {
        doc /* Finds the plain scalars of a document with the context that the rules for truthy, octal, and float values need: whether a tag or a key indicator stands before the scalar and whether the document declares YAML 1.2. It also defines the edit and finding types that the value rules expose to a fix. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.YamlLint/Rules/PlainScalarScanner.cs",
                "src/DemaConsulting.YamlLint/Rules/PlainScalar.cs",
                "src/DemaConsulting.YamlLint/Rules/ValueEdit.cs",
                "src/DemaConsulting.YamlLint/Rules/ValueFinding.cs"
            );
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/PlainScalarScannerTests.cs");
            designFiles = ("docs/design/yamllint/rules/plain-scalar-scanner.md");
            verificationFiles = ("docs/verification/yamllint/rules/plain-scalar-scanner.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/plain-scalar-scanner.yaml");
        }
    }

    // The scanner reads the text of the document and its token view
    dependency PlainScalarScanner to YamlLint_SourceDocument::SourceDocument;
    // The scanner reads the kinds, styles, and extents of the tokens
    dependency PlainScalarScanner to YamlLint_TokenStream::TokenStream;
}
