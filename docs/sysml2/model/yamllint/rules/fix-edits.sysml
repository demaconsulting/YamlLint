package YamlLint_FixEdits {
    private import SoftwareItemMetadata::*;

    part def FixEdits {
        doc /* The edits that more than one fixable rule needs: removing a document marker, moving the lines of a block when an indicator loses spaces, and finding the lines of block scalar content. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.YamlLint/Rules/FixEdits.cs",
                "src/DemaConsulting.YamlLint/Rules/BlockScalarContent.cs"
            );
            testFiles = (
                "test/DemaConsulting.YamlLint.Tests/Rules/FixEditsTests.cs",
                "test/DemaConsulting.YamlLint.Tests/Rules/BlockScalarContentTests.cs"
            );
            designFiles = ("docs/design/yamllint/rules/fix-edits.md");
            verificationFiles = ("docs/verification/yamllint/rules/fix-edits.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/fix-edits.yaml");
        }
    }

    // The edits are created with the fix and edit types of the fixable rule contract
    dependency FixEdits to YamlLint_FixableRule::FixableRule;
    // The edits refer to the lines of the document
    dependency FixEdits to YamlLint_SourceDocument::SourceDocument;
    // The markers, indicators, and block scalars are found from the tokens
    dependency FixEdits to YamlLint_TokenStream::TokenStream;
}
