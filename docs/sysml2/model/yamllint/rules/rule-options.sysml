package YamlLint_RuleOptions {
    private import SoftwareItemMetadata::*;

    part def RuleOptions {
        doc /* Typed rule option values and the reader that validates a rule's options. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.YamlLint/Rules/OptionKind.cs",
                "src/DemaConsulting.YamlLint/Rules/OptionValue.cs",
                "src/DemaConsulting.YamlLint/Rules/OptionReader.cs",
                "src/DemaConsulting.YamlLint/Rules/RuleOptionProblem.cs",
                "src/DemaConsulting.YamlLint/Rules/ForbidMode.cs",
                "src/DemaConsulting.YamlLint/Rules/PatternSet.cs"
            );
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/RuleOptionsTests.cs");
            designFiles = ("docs/design/yamllint/rules/rule-options.md");
            verificationFiles = ("docs/verification/yamllint/rules/rule-options.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/rule-options.yaml");
        }
    }
}
