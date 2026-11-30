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
     * provides YAML linting and fixing for .NET projects.
     */

    part def YamlLintToolSystem {
        doc /* The YamlLintTool system as a whole. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.YamlLint.Tool.Tests/IntegrationTests.cs");
            designFiles = ("docs/design/yamllint-tool.md");
            verificationFiles = ("docs/verification/yamllint-tool.md");
            requirementFiles = ("docs/reqstream/yamllint-tool.yaml");
        }

        part program : Program;
        part cli : CliSubsystem;
        part selfTest : SelfTestSubsystem;
        part utilities : UtilitiesSubsystem;
        part helpCards : HelpCards;
    }
}
