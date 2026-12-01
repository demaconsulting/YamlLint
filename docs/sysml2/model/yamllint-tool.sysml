package YamlLintTool {
    public import YamlLintTool_Program::*;
    public import YamlLintTool_CliSubsystem::*;
    public import YamlLintTool_SelfTestSubsystem::*;
    public import YamlLintTool_UtilitiesSubsystem::*;
    private import SoftwareItemMetadata::*;
    private import OtsDependencies::*;

    doc
    /*
     * YamlLintTool is the .NET command-line application (command yamllint) that
     * provides YAML linting and fixing for .NET projects. It is a thin front-end
     * only: argument parsing, console and log output, exit codes, self-validation,
     * and calling the YamlLint library. All linting and fixing logic lives in the library.
     */

    part def YamlLintToolSystem {
        doc /* The YamlLintTool system as a whole: the thin command-line front-end over the YamlLint library. */

        metadata info : SoftwareInfo {
            testFiles = (
                "test/DemaConsulting.YamlLint.Tool.Tests/IntegrationTests.cs",
                "test/DemaConsulting.YamlLint.Tool.Tests/TestSupport/ResultsFileAssert.cs"
            );
            designFiles = ("docs/design/yamllint-tool.md");
            verificationFiles = ("docs/verification/yamllint-tool.md");
            requirementFiles = ("docs/reqstream/yamllint-tool.yaml");
        }

        part program : Program;
        part cli : CliSubsystem;
        part selfTest : SelfTestSubsystem;
        part utilities : UtilitiesSubsystem;
        part helpCards : HelpCards;
        part testResults : TestResults;
    }

    // The tool is a thin command-line front-end: every linting and fixing capability lives in the
    // DemaConsulting.YamlLint library, which the tool calls but does not contain.
    dependency YamlLintToolDependsOnYamlLint from YamlLintToolSystem to YamlLint::YamlLintSystem;
}
