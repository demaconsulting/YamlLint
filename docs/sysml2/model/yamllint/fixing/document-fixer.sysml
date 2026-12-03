package YamlLint_DocumentFixer {
    private import SoftwareItemMetadata::*;

    part def DocumentFixer {
        doc /* The fixing loop for one document: checks it, applies the fixes in phases, verifies that the loaded data is unchanged, refuses the fixes that change it, and repeats until nothing more can be fixed. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.YamlLint/Fixing/DocumentFixer.cs",
                "src/DemaConsulting.YamlLint/Fixing/FixOutcome.cs"
            );
            testFiles = (
                "test/DemaConsulting.YamlLint.Tests/Fixing/DocumentFixerTests.cs",
                "test/DemaConsulting.YamlLint.Tests/TestSupport/FakeFixableRule.cs"
            );
            designFiles = ("docs/design/yamllint/fixing/document-fixer.md");
            verificationFiles = ("docs/verification/yamllint/fixing/document-fixer.md");
            requirementFiles = ("docs/reqstream/yamllint/fixing/document-fixer.yaml");
        }
    }

    // The problems and the fixes of each pass come from the document linter
    dependency DocumentFixer to YamlLint_DocumentLinter::DocumentLinter;
    // The edits of the fixes of a pass are collected and applied by the text editor
    dependency DocumentFixer to YamlLint_TextEditor::TextEditor;
    // The data before and after a pass is compared by the snapshot
    dependency DocumentFixer to YamlLint_DataSnapshot::DataSnapshot;
    // The fixes are made by rules that implement the fixable rule contract, with phases, safety, and data relaxations
    dependency DocumentFixer to YamlLint_FixableRule::FixableRule;
}
