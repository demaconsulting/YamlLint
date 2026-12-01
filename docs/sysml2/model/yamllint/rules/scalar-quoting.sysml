package YamlLint_ScalarQuoting {
    private import SoftwareItemMetadata::*;

    part def ScalarQuoting {
        doc /* The decision whether a string needs quotes to keep its value when it is written as a plain scalar. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint/Rules/ScalarQuoting.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/ScalarQuotingTests.cs");
            designFiles = ("docs/design/yamllint/rules/scalar-quoting.md");
            verificationFiles = ("docs/verification/yamllint/rules/scalar-quoting.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/scalar-quoting.yaml");
        }
    }

    // The decision scans a candidate text with the YamlDotNet scanner to see whether it reads back as one plain scalar
    dependency ScalarQuoting to OtsDependencies::YamlDotNet;
    // The regular expressions of the implicit types have a time limit that the pattern set defines
    dependency ScalarQuoting to YamlLint_RuleOptions::RuleOptions;
}
