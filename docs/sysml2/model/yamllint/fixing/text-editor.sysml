package YamlLint_TextEditor {
    private import SoftwareItemMetadata::*;

    part def TextEditor {
        doc /* Applies a set of text edits to a text at once and collects the edits of a pass without conflicts. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint/Fixing/TextEditor.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Fixing/TextEditorTests.cs");
            designFiles = ("docs/design/yamllint/fixing/text-editor.md");
            verificationFiles = ("docs/verification/yamllint/fixing/text-editor.md");
            requirementFiles = ("docs/reqstream/yamllint/fixing/text-editor.yaml");
        }
    }

    // An edit and the rule for when two edits conflict belong to the fixable rule contract
    dependency TextEditor to YamlLint_FixableRule::FixableRule;
}
