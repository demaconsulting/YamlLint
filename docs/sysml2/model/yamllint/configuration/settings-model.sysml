package YamlLint_SettingsModel {
    private import SoftwareItemMetadata::*;

    part def SettingsModel {
        doc /* The immutable settings of a lint run, the built-in default and relaxed configurations, and the overlay that applies a configuration on top of the one it extends. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.YamlLint/Configuration/YamlLintSettings.cs",
                "src/DemaConsulting.YamlLint/Configuration/RuleSettings.cs",
                "src/DemaConsulting.YamlLint/Configuration/RuleLevel.cs",
                "src/DemaConsulting.YamlLint/Configuration/Presets.cs",
                "src/DemaConsulting.YamlLint/Configuration/ConfigLayer.cs",
                "src/DemaConsulting.YamlLint/Configuration/RuleOverride.cs",
                "src/DemaConsulting.YamlLint/Configuration/SettingsOverlay.cs"
            );
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Configuration/SettingsModelTests.cs");
            designFiles = ("docs/design/yamllint/configuration/settings-model.md");
            verificationFiles = ("docs/verification/yamllint/configuration/settings-model.md");
            requirementFiles = ("docs/reqstream/yamllint/configuration/settings-model.yaml");
        }
    }

    // The settings of every rule are keyed by the names of the catalog
    dependency SettingsModel to YamlLint_RuleCatalog::RuleCatalog;
    // Rule options are stored as typed option values
    dependency SettingsModel to YamlLint_RuleOptions::RuleOptions;
    // The ignored paths are stored as pattern sets
    dependency SettingsModel to YamlLint_IgnorePatternSet::IgnorePatternSet;
}
