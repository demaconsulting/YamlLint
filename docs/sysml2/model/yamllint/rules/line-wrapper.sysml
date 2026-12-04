package YamlLint_LineWrapper {
    private import SoftwareItemMetadata::*;

    part def LineWrapper {
        doc /* The wrapping policy of the line-length fix: re-wraps comments, breaks scalars and flow collections at spaces and commas in their style, re-flows folded paragraphs, folds quoted text with line breaks under unsafe fixes, never moves a comment off its line, and reports with a reason each line that it cannot shorten exactly. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.YamlLint/Rules/LineWrapPlanner.cs",
                "src/DemaConsulting.YamlLint/Rules/GreedyBreaker.cs",
                "src/DemaConsulting.YamlLint/Rules/CommentWrapper.cs",
                "src/DemaConsulting.YamlLint/Rules/FoldedScalarWriter.cs",
                "src/DemaConsulting.YamlLint/Rules/QuotedScalarWriter.cs"
            );
            testFiles = (
                "test/DemaConsulting.YamlLint.Tests/Rules/GreedyBreakerTests.cs",
                "test/DemaConsulting.YamlLint.Tests/Rules/CommentWrapperTests.cs",
                "test/DemaConsulting.YamlLint.Tests/Rules/FoldedScalarWriterTests.cs",
                "test/DemaConsulting.YamlLint.Tests/Rules/QuotedScalarWriterTests.cs"
            );
            designFiles = ("docs/design/yamllint/rules/line-wrapper.md");
            verificationFiles = ("docs/verification/yamllint/rules/line-wrapper.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/line-wrapper.yaml");
        }
    }

    // The planner reads the lines, tokens, and comments of the document
    dependency LineWrapper to YamlLint_SourceDocument::SourceDocument;
    dependency LineWrapper to YamlLint_TokenStream::TokenStream;
    // The wrapping produces edits of the fixable rule contract
    dependency LineWrapper to YamlLint_FixableRule::FixableRule;
    // A plain scalar is rewritten as a quoted one, for the scalar text fixer, only when it is text
    dependency LineWrapper to YamlLint_ScalarResolver::ScalarResolver;
    // The value of a scalar for its fold and its rewrite comes from the YamlDotNet parser events
    dependency LineWrapper to OtsDependencies::YamlDotNet;
}
