package YamlLint_SettingsLoader {
    private import SoftwareItemMetadata::*;

    part def SettingsLoader {
        doc /* Loads yamllint-format configuration into settings, resolving extends and reporting every error with its file, line, and column. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.YamlLint/Configuration/SettingsLoader.cs",
                "src/DemaConsulting.YamlLint/Configuration/SettingsLoader.Rules.cs",
                "src/DemaConsulting.YamlLint/Configuration/SettingsLoader.Ignore.cs",
                "src/DemaConsulting.YamlLint/Configuration/PositionTrackingParser.cs",
                "src/DemaConsulting.YamlLint/Configuration/SettingsDiagnostic.cs",
                "src/DemaConsulting.YamlLint/Configuration/SettingsLoadResult.cs"
            );
            testFiles = (
                "test/DemaConsulting.YamlLint.Tests/Configuration/SettingsLoaderTests.cs",
                "test/DemaConsulting.YamlLint.Tests/Configuration/SettingsLoaderFileTests.cs"
            );
            designFiles = ("docs/design/yamllint/configuration/settings-loader.md");
            verificationFiles = ("docs/verification/yamllint/configuration/settings-loader.md");
            requirementFiles = ("docs/reqstream/yamllint/configuration/settings-loader.yaml");
        }
    }

    // The configuration is read through the YamlDotNet node model
    dependency SettingsLoader to OtsDependencies::YamlDotNet;
    // Which exceptions of the YAML library are failures of the text is decided in one place
    dependency SettingsLoader to YamlLint_TokenStream::TokenStream;
    // The presets, the overlay, and the model that the loader returns
    dependency SettingsLoader to YamlLint_SettingsModel::SettingsModel;
    // Rule names are validated and options are checked by creating rules through the catalog
    dependency SettingsLoader to YamlLint_RuleCatalog::RuleCatalog;
    // Options are converted to typed option values
    dependency SettingsLoader to YamlLint_RuleOptions::RuleOptions;
    // The ignored paths are parsed into pattern sets
    dependency SettingsLoader to YamlLint_IgnorePatternSet::IgnorePatternSet;
}
