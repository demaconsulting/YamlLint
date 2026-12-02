package YamlLint_TokenSpacing {
    private import SoftwareItemMetadata::*;

    part def TokenSpacing {
        doc /* The measurement of the spaces between two neighboring tokens on one line, which the spacing rules share. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint/Rules/TokenSpacing.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/TokenSpacingTests.cs");
            designFiles = ("docs/design/yamllint/rules/token-spacing.md");
            verificationFiles = ("docs/verification/yamllint/rules/token-spacing.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/token-spacing.yaml");
        }
    }

    // The measurement reads the tokens, their extents, and the neighbors of a token from the token view
    dependency TokenSpacing to YamlLint_TokenStream::TokenStream;
    // The measurement also gives the edit that fixes a gap, with the fix and edit types of the fixable rule contract
    dependency TokenSpacing to YamlLint_FixableRule::FixableRule;
    dependency TokenSpacing to YamlLint_SourceDocument::SourceDocument;
}
