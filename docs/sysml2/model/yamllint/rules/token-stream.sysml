package YamlLint_TokenStream {
    private import SoftwareItemMetadata::*;

    part def TokenStream {
        doc /* The token view of a document: the tokens and comments that the YAML scanner reads from its text, with exact extents and the failure of the scanner. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.YamlLint/Rules/TokenStream.cs",
                "src/DemaConsulting.YamlLint/Rules/LenientYaml.cs",
                "src/DemaConsulting.YamlLint/Rules/LenientLayout.cs",
                "src/DemaConsulting.YamlLint/Rules/SourceToken.cs",
                "src/DemaConsulting.YamlLint/Rules/SourceComment.cs",
                "src/DemaConsulting.YamlLint/Rules/SourcePosition.cs",
                "src/DemaConsulting.YamlLint/Rules/TokenFailure.cs",
                "src/DemaConsulting.YamlLint/Rules/TokenKind.cs",
                "src/DemaConsulting.YamlLint/Rules/TokenScalarStyle.cs"
            );
            testFiles = (
                "test/DemaConsulting.YamlLint.Tests/Rules/TokenStreamTests.cs",
                "test/DemaConsulting.YamlLint.Tests/Rules/LenientYamlTests.cs",
                "test/DemaConsulting.YamlLint.Tests/Rules/LenientLayoutTests.cs",
                "test/DemaConsulting.YamlLint.Tests/Linting/OldReaderCompatibilityTests.cs"
            );
            designFiles = ("docs/design/yamllint/rules/token-stream.md");
            verificationFiles = ("docs/verification/yamllint/rules/token-stream.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/token-stream.yaml");
        }
    }

    // The tokens are read with the SharpYaml scanner, and the events of a document with its parser, both through the
    // lenient layer of this unit; the unit is the only one of the subsystem that creates them
    dependency TokenStream to OtsDependencies::SharpYaml;
    // The text, the line table, and the conversion of an offset into a position come from the document
    dependency TokenStream to YamlLint_SourceDocument::SourceDocument;
    // The tokens stop where the scanner of PyYAML would fail, which the strictness unit finds
    dependency TokenStream to YamlLint_PyYamlStrictness::PyYamlStrictness;
}
