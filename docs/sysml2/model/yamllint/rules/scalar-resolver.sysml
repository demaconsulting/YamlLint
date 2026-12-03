package YamlLint_ScalarResolver {
    private import SoftwareItemMetadata::*;

    part def ScalarResolver {
        doc /* Resolves a plain scalar the way a YAML 1.1 loader and a YAML 1.2 core schema loader do, so that two spellings of one value compare equal and two values that load differently do not. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint/Rules/ScalarResolver.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Rules/ScalarResolverTests.cs");
            designFiles = ("docs/design/yamllint/rules/scalar-resolver.md");
            verificationFiles = ("docs/verification/yamllint/rules/scalar-resolver.md");
            requirementFiles = ("docs/reqstream/yamllint/rules/scalar-resolver.yaml");
        }
    }
}
