package YamlLint_SyntaxChecker {
    private import SoftwareItemMetadata::*;

    part def SyntaxChecker {
        doc /* Checks that a text is well-formed YAML and reports the first syntax error with its position. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint/Linting/SyntaxChecker.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Linting/SyntaxCheckerTests.cs");
            designFiles = ("docs/design/yamllint/linting/syntax-checker.md");
            verificationFiles = ("docs/verification/yamllint/linting/syntax-checker.md");
            requirementFiles = ("docs/reqstream/yamllint/linting/syntax-checker.yaml");
        }
    }

    // The text is parsed with the YamlDotNet event parser
    dependency SyntaxChecker to OtsDependencies::YamlDotNet;
    // The failure of the PyYAML scanner that the token view stopped at is read from the document
    dependency SyntaxChecker to YamlLint_SourceDocument::SourceDocument;
    // The text that PyYAML rejects and the YAML library accepts is found by the strictness unit
    dependency SyntaxChecker to YamlLint_PyYamlStrictness::PyYamlStrictness;
    // Which exceptions of the YAML library are failures of the text is decided in one place
    dependency SyntaxChecker to YamlLint_TokenStream::TokenStream;
}
