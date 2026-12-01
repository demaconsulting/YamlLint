package YamlLint_LintingSubsystem {
    public import YamlLint_YamlLinter::*;
    public import YamlLint_DocumentLinter::*;
    public import YamlLint_SyntaxChecker::*;
    public import YamlLint_DirectiveMap::*;
    public import YamlLint_SourceReader::*;
    private import SoftwareItemMetadata::*;

    part def LintingSubsystem {
        doc /* The linting engine: reads files, checks YAML syntax, runs the configured rules, honors directive comments, levels, and ignore patterns, and returns the problems. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Linting/LintingSubsystemTests.cs");
            designFiles = ("docs/design/yamllint/linting.md");
            verificationFiles = ("docs/verification/yamllint/linting.md");
            requirementFiles = ("docs/reqstream/yamllint/linting.yaml");
        }

        part yamlLinter : YamlLinter;
        part documentLinter : DocumentLinter;
        part syntaxChecker : SyntaxChecker;
        part directiveMap : DirectiveMap;
        part sourceReader : SourceReader;
    }
}
