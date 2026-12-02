package YamlLint_PyYamlStrictness {
    private import SoftwareItemMetadata::*;

    part def PyYamlStrictness {
        doc /* Finds the text that the YAML reader of the library accepts (YAML 1.2) and that PyYAML, and so Python yamllint (YAML 1.1), rejects: tabs where a token must start, anchor names, directives, documents after a document end marker, colons without a key, and a few more constructs of flow collections. It gives the position and the reason of PyYAML. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint/Rules/PyYamlStrictness.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/PyYamlStrictnessTests.cs");
            designFiles = ("docs/design/yamllint/rules/py-yaml-strictness.md");
            verificationFiles = ("docs/verification/yamllint/rules/py-yaml-strictness.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/py-yaml-strictness.yaml");
        }
    }

    // The checks read the text, the lines, and the positions of the document
    dependency PyYamlStrictness to YamlLint_SourceDocument::SourceDocument;
    // The checks read the kinds, styles, and extents of the tokens, and give a failure like that of the scanner
    dependency PyYamlStrictness to YamlLint_TokenStream::TokenStream;
}
