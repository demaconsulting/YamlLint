package YamlLint_SourceReader {
    private import SoftwareItemMetadata::*;

    part def SourceReader {
        doc /* Turns the bytes of a file into text, detecting the encoding from a byte order mark and rejecting invalid bytes, and encodes a text back in the encoding of the original bytes. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.YamlLint/Linting/SourceReader.cs");
            testFiles = ("test/DemaConsulting.YamlLint.Tests/Linting/SourceReaderTests.cs");
            designFiles = ("docs/design/yamllint/linting/source-reader.md");
            verificationFiles = ("docs/verification/yamllint/linting/source-reader.md");
            requirementFiles = ("docs/reqstream/yamllint/linting/source-reader.yaml");
        }
    }
}
