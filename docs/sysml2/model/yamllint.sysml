package YamlLint {
    public import YamlLint_ConfigurationSubsystem::*;
    public import YamlLint_FileSelectionSubsystem::*;
    public import YamlLint_LintingSubsystem::*;
    public import YamlLint_RulesSubsystem::*;
    public import YamlLint_FixingSubsystem::*;
    private import SoftwareItemMetadata::*;
    private import OtsDependencies::*;

    doc
    /*
     * YamlLint is the DemaConsulting.YamlLint .NET library. It owns ALL linting and fixing
     * logic - yamllint-compatible configuration loading, file discovery, YAML parsing, lint
     * rules, fixes, and results - and is distributed as a NuGet package. It is consumed by
     * the yamllint command-line tool (a thin front-end) and by any other .NET application,
     * and never depends on the tool.
     */

    part def YamlLintSystem {
        doc /* The DemaConsulting.YamlLint library system as a whole: the home of all linting and fixing logic. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.YamlLint.Tests/YamlLintTests.cs");
            designFiles = ("docs/design/yamllint.md");
            verificationFiles = ("docs/verification/yamllint.md");
            requirementFiles = ("docs/reqstream/yamllint.yaml");
        }

        part configuration : ConfigurationSubsystem;
        part fileSelection : FileSelectionSubsystem;
        part linting : LintingSubsystem;
        part rules : RulesSubsystem;
        part fixing : FixingSubsystem;
        part yamlDotNet : YamlDotNet;
    }
}
