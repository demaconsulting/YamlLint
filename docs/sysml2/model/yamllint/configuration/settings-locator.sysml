package YamlLint_SettingsLocator {
    private import SoftwareItemMetadata::*;

    part def SettingsLocator {
        doc /* Finds the configuration file that applies to a directory by searching the directory and its parents. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint/Configuration/SettingsLocator.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Configuration/SettingsLocatorTests.cs");
            designFiles = ("docs/design/yamllint/configuration/settings-locator.md");
            verificationFiles = ("docs/verification/yamllint/configuration/settings-locator.md");
            requirementFiles = ("docs/reqstream/yamllint/configuration/settings-locator.yaml");
        }
    }
}
