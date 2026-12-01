package YamlLint_ConfigurationSubsystem {
    public import YamlLint_SettingsModel::*;
    public import YamlLint_SettingsLoader::*;
    public import YamlLint_SettingsLocator::*;
    public import YamlLint_SettingsResolver::*;
    private import SoftwareItemMetadata::*;

    part def ConfigurationSubsystem {
        doc /* The loading of yamllint-format configuration into immutable settings, the built-in default and relaxed configurations, the search for the configuration file, and the choice of the configuration that applies to a run. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Configuration/ConfigurationSubsystemTests.cs");
            designFiles = ("docs/design/yamllint/configuration.md");
            verificationFiles = ("docs/verification/yamllint/configuration.md");
            requirementFiles = ("docs/reqstream/yamllint/configuration.yaml");
        }

        part settingsModel : SettingsModel;
        part settingsLoader : SettingsLoader;
        part settingsLocator : SettingsLocator;
        part settingsResolver : SettingsResolver;
    }
}
