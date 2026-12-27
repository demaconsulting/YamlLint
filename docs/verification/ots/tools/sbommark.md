## SbomMark Verification

This document provides the verification evidence for the `SbomMark` OTS software item. Requirements for this
OTS item are defined in the SbomMark OTS Software Requirements document.

### Required Functionality

SbomMark embeds a CycloneDX 1.6 and an SPDX 2.3 SBOM in the library package and in the tool package during
`dotnet pack`, and its `sbommark` command verifies that the SBOMs describe the files of each package and checks
them against a conformance profile. It also extracts the SBOMs as standalone files for the release assets, and
writes the dependency report, including the build-time components, for the Build Notes.

### Verification Approach

SbomMark is verified by three complementary layers of evidence. First, the CI build job runs
`dotnet sbommark --validate --results artifacts/sbommark-self-validation-{os}.trx`, exercising SbomMark's
built-in self-validation suite and recording the results for ReqStream.

Second, after the tool package is packed the CI build job loops over the packages in `packages/*.nupkg` and,
for each package it just built, runs `dotnet sbommark verify <package>` and
`dotnet sbommark check <package> --profile ntia-2021`. Either command exits with an error on any finding, so a
package whose SBOMs do not match its files, or that lacks an NTIA 2021 minimum element, fails the build. An
informational step also runs `dotnet sbommark check <package> --profile bsi-tr-03183-2` for each package; it
reports the BSI TR-03183-2 status and never fails the job. The job then runs
`dotnet sbommark extract <package> --output packages` for each package, which fails the build if a package
embeds no SBOM.

Third, FileAssert checks the outputs. It asserts that each package contains exactly one CycloneDX 1.6 and one
SPDX 2.3 SBOM at their standard paths, and that each SBOM names the package it describes. The library package is
asserted with the `packages` tag before the tool package is packed (the library package id is a prefix of the tool
package id), and the tool package and the extracted SBOMs with
`dotnet fileassert --results artifacts/fileassert-sbommark-{os}.trx sbommark` after the extraction, which asserts
that the extraction wrote one standalone SBOM of each format for each package before the job uploads them for the
release. The documentation job runs `dotnet fileassert --results artifacts/fileassert-build-notes.trx build-notes`,
which asserts that the dependency report generated with `--build-dependencies` lists the shipped and the
build-time components.

### Test Environment

The tests run in the standard CI build job, after the Release build, the packing of the library, and the packing of
the tool. No network access or external services are required beyond restoring the packages.

### Acceptance Criteria

- The SbomMark self-validation passes without error.
- `sbommark verify` and `sbommark check --profile ntia-2021` report no finding for the library package and the
  tool package.
- Each FileAssert package assertion passes without error.
- The requirement `YamlLint-OTS-SbomMark` is linked to the named test identifiers in the ReqStream trace matrix.

### Test Scenarios

#### SbomMarkTool_GenerateBothFormats

**Scenario**: SbomMark self-validation generates the SBOMs of a package.

**Expected**: Writes both a CycloneDX and an SPDX document.

**Requirement coverage**: `YamlLint-OTS-SbomMark`.

#### SbomMarkTool_VerifyPackage

**Scenario**: SbomMark self-validation verifies a package against its embedded SBOMs.

**Expected**: Reports that the package matches its SBOMs.

**Requirement coverage**: `YamlLint-OTS-SbomMark`.

#### SbomMarkTool_ExtractSidecars

**Scenario**: SbomMark self-validation extracts the embedded SBOMs of a package as standalone files.

**Expected**: Writes the standalone CycloneDX and SPDX SBOMs of the package.

**Requirement coverage**: `YamlLint-OTS-SbomMark`.

#### SbomMarkTool_ReportDependencies

**Scenario**: SbomMark self-validation writes the dependency report of a package.

**Expected**: Writes the dependency report of the package as Markdown.

**Requirement coverage**: `YamlLint-OTS-SbomMark`.

#### SbomMark_LibraryPackageSboms

**Scenario**: After `dotnet pack` of the library, FileAssert checks the entries of the library package.

**Expected**: The package contains one `_manifest/cyclonedx_1.6/manifest.cdx.json` entry that names CycloneDX and
the `DemaConsulting.YamlLint` package, and one `_manifest/spdx_2.3/manifest.spdx.json` entry that names SPDX-2.3.

**Requirement coverage**: `YamlLint-OTS-SbomMark`.

#### SbomMark_ToolPackageSboms

**Scenario**: After `dotnet pack` of the tool, FileAssert checks the entries of the tool package.

**Expected**: The package contains one `_manifest/cyclonedx_1.6/manifest.cdx.json` entry that names CycloneDX and
the `DemaConsulting.YamlLint.Tool` package, and one `_manifest/spdx_2.3/manifest.spdx.json` entry that names
SPDX-2.3.

**Requirement coverage**: `YamlLint-OTS-SbomMark`.

#### SbomMark_ExtractedSboms

**Scenario**: After `sbommark extract`, FileAssert checks the standalone SBOMs that the release attaches as assets.

**Expected**: The package folder contains one `DemaConsulting.YamlLint.Tool.*.cdx.json` file that names CycloneDX
and the package URL of the tool package and one `DemaConsulting.YamlLint.Tool.*.spdx.json` file that names SPDX-2.3
and the package, and the same two formats for the library package (two files of each format in total).

**Requirement coverage**: `YamlLint-OTS-SbomMark`.

#### SbomMark_ReportBuildDependencies

**Scenario**: After `sbommark report --build-dependencies`, FileAssert checks the dependency report that the Build
Notes include.

**Expected**: The report contains the Library Dependency Report and Tool Dependency Report titles, the Shipped
Components section, the Build-Time and Development Dependencies section, and the build-time component
`Microsoft.SourceLink.GitHub`.

**Requirement coverage**: `YamlLint-OTS-SbomMark`.

### Requirements Coverage

- **`YamlLint-OTS-SbomMark`**: SbomMarkTool_GenerateBothFormats, SbomMarkTool_VerifyPackage,
  SbomMarkTool_ExtractSidecars, SbomMarkTool_ReportDependencies, SbomMark_LibraryPackageSboms,
  SbomMark_ToolPackageSboms, SbomMark_ExtractedSboms, SbomMark_ReportBuildDependencies
