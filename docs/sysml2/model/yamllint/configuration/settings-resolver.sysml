package YamlLint_SettingsResolver {
    private import SoftwareItemMetadata::*;

    part def SettingsResolver {
        doc /* Decides which configuration applies to a lint run (an explicit file, explicit data, the nearest configuration file, or the defaults), loads it, and reports the directory that its ignore patterns are relative to. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint/Configuration/SettingsResolver.cs", "src/DemaConsulting.YamlLint/Configuration/SettingsResolveResult.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Configuration/SettingsResolverTests.cs");
            designFiles = ("docs/design/yamllint/configuration/settings-resolver.md");
            verificationFiles = ("docs/verification/yamllint/configuration/settings-resolver.md");
            requirementFiles = ("docs/reqstream/yamllint/configuration/settings-resolver.yaml");
        }
    }

    // The explicit file or data is loaded and validated by the settings loader
    dependency SettingsResolver to YamlLint_SettingsLoader::SettingsLoader;
    // The nearest configuration file is found with the settings locator
    dependency SettingsResolver to YamlLint_SettingsLocator::SettingsLocator;
    // The default settings come from the settings model
    dependency SettingsResolver to YamlLint_SettingsModel::SettingsModel;
}
