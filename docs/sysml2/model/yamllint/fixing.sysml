package YamlLint_FixingSubsystem {
    public import YamlLint_YamlFixer::*;
    public import YamlLint_DocumentFixer::*;
    public import YamlLint_TextEditor::*;
    public import YamlLint_DataSnapshot::*;
    public import YamlLint_UnifiedDiff::*;
    private import SoftwareItemMetadata::*;

    part def FixingSubsystem {
        doc /* The fixing engine: fixes a text or files with the enabled rules, applies the fixes in passes, verifies that the loaded data is unchanged, refuses a fix that would change it, and writes the files that changed. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Fixing/FixingSubsystemTests.cs");
            designFiles = ("docs/design/yamllint/fixing.md");
            verificationFiles = ("docs/verification/yamllint/fixing.md");
            requirementFiles = ("docs/reqstream/yamllint/fixing.yaml");
        }

        part yamlFixer : YamlFixer;
        part documentFixer : DocumentFixer;
        part textEditor : TextEditor;
        part dataSnapshot : DataSnapshot;
        part unifiedDiff : UnifiedDiff;
    }
}
