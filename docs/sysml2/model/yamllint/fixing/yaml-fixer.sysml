package YamlLint_YamlFixer {
    private import SoftwareItemMetadata::*;

    part def YamlFixer {
        doc /* The public entry point of fixing: fixes a text or the files of a request and returns the fixed files, the applied and refused fixes, the remaining problems, and the failures. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.YamlLint/Fixing/YamlFixer.cs",
                "src/DemaConsulting.YamlLint/Fixing/FixedFile.cs",
                "src/DemaConsulting.YamlLint/Fixing/FixResult.cs",
                "src/DemaConsulting.YamlLint/Fixing/FixFilesRequest.cs",
                "src/DemaConsulting.YamlLint/Fixing/FixOptions.cs",
                "src/DemaConsulting.YamlLint/Fixing/AppliedFix.cs",
                "src/DemaConsulting.YamlLint/Fixing/RefusedFix.cs"
            );
            testFiles = (
                "test/DemaConsulting.YamlLint.Tests/Fixing/YamlFixerTests.cs",
                "test/DemaConsulting.YamlLint.Tests/Fixing/YamlFixerFilesTests.cs",
                "test/DemaConsulting.YamlLint.Tests/Fixing/FixedFileTests.cs",
                "test/DemaConsulting.YamlLint.Tests/Fixing/FixResultTests.cs",
                "test/DemaConsulting.YamlLint.Tests/Fixing/FixFilesRequestTests.cs",
                "test/DemaConsulting.YamlLint.Tests/Fixing/FixOptionsTests.cs",
                "test/DemaConsulting.YamlLint.Tests/Fixing/AppliedFixTests.cs",
                "test/DemaConsulting.YamlLint.Tests/Fixing/FixInvariantTests.cs"
            );
            designFiles = ("docs/design/yamllint/fixing/yaml-fixer.md");
            verificationFiles = ("docs/verification/yamllint/fixing/yaml-fixer.md");
            requirementFiles = ("docs/reqstream/yamllint/fixing/yaml-fixer.yaml");
        }
    }

    // Each document is fixed by the loop
    dependency YamlFixer to YamlLint_DocumentFixer::DocumentFixer;
    // The diff of a fixed file is created by the diff unit
    dependency YamlFixer to YamlLint_UnifiedDiff::UnifiedDiff;
    // The rules are configured by the document linter, which also gives the problems and the fixes
    dependency YamlFixer to YamlLint_DocumentLinter::DocumentLinter;
    // The bytes of a file are decoded and the fixed text is encoded in the encoding of the file
    dependency YamlFixer to YamlLint_SourceReader::SourceReader;
    // A file is read and its path for the ignore patterns is derived the way the linter does it
    dependency YamlFixer to YamlLint_YamlLinter::YamlLinter;
    // The files to fix are selected with the file selector
    dependency YamlFixer to YamlLint_FileSelector::FileSelector;
    // The settings select the files and configure the rules
    dependency YamlFixer to YamlLint_SettingsModel::SettingsModel;
}
