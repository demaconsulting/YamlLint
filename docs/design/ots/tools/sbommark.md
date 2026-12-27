## SbomMark

This document describes the integration and usage design for the `SbomMark` OTS software item.

### Purpose

SbomMark (`DemaConsulting.SbomMark.MSBuild` and `DemaConsulting.SbomMark.Tool`) is chosen to give each package
of the repository (the `DemaConsulting.YamlLint` library and the `DemaConsulting.YamlLint.Tool` tool) its
software bill of materials (SBOM): a CycloneDX 1.6 and an SPDX 2.3 document that describe the package, the
components it contains, and the files it ships. Consumers of the packages can use them to inventory their
dependencies and match them against vulnerability data.

### Features Used

- Generation of the SBOMs during `dotnet pack`, embedded in each package at
  `_manifest/cyclonedx_1.6/manifest.cdx.json` and `_manifest/spdx_2.3/manifest.spdx.json`
- Package verification (`sbommark verify`), which compares every file of the package with the files that the
  SBOM lists
- Conformance checking (`sbommark check --profile ntia-2021`), which evaluates the SBOM against the NTIA 2021
  minimum elements
- Extraction (`sbommark extract`), which writes the embedded SBOMs as standalone files that carry the SHA-512 of
  the package, for the release assets
- The dependency report (`sbommark report`), which lists the shipped and the build-time components for the
  Build Notes
- Built-in self-validation suite (`--validate`)

### Integration Pattern

The MSBuild extension is a build-time package reference of both packable projects (`PrivateAssets="all"`), so it never
becomes a dependency of the packages. The projects set no SBOM identity or supplier properties: the identity of each
SBOM comes from the nuspec of its package, and the supplier defaults to the package authors. The settings that both
packages share are in `src/Directory.Build.props`: `SbomMarkConformance` is `ntia-2021`, so that `dotnet pack`
evaluates the same conformance profile as the CI gate; `SbomMarkRandomIdentity` is `true` and
`SbomMarkNamespaceBaseUri` is `https://github.com/demaconsulting/YamlLint/sbom`, so that every pack gives its SBOMs a
random SPDX document namespace and CycloneDX serial number under a namespace base that the repository owns (the
default identity, derived from the package name and version, would be shared by the packages of the three CI
operating systems and by every rebuild of a version); and `SBM3046` and `SBM3049` are in `WarningsNotAsErrors`, so
that a stale license review stays a visible warning and does not fail a dependency bump. The same file holds the
reviewed license conclusion (`SbomMarkConclude`) of the YamlDotNet package that both packages ship, and the tool
project lists the conclusions of the other third-party packages it ships, so that each of them carries a concluded
license in the SBOM. The tool project also lists `DemaConsulting.YamlLint` in `SbomMarkPublishedProjects`: the
library is bundled in the tool package through a project reference and is also published as its own package, so its
component keeps the package identity and the version of the release. The extension reads the restore graph of each
project, so no staging target is needed.

The `sbommark` command is also consumed as a dotnet tool restored from the tool manifest. The CI build job
runs `dotnet sbommark --validate --results artifacts/sbommark-self-validation-{os}.trx` before the build. After
the tool package is packed it loops over `packages/*.nupkg` (the library and the tool package) and, for each
one, runs `dotnet sbommark verify <package>` and `dotnet sbommark check <package> --profile ntia-2021`, which
fail the build on any finding. A further informational step runs
`dotnet sbommark check <package> --profile bsi-tr-03183-2` for each package and never fails the job. The build job
then runs `dotnet sbommark extract <package> --output packages` for each package, which writes
`<package>.<version>.cdx.json` and `<package>.<version>.spdx.json` next to it; they are uploaded with the packages,
so that the release attaches them as assets. FileAssert
asserts that each package contains both SBOMs: the library package with the other library package assertions
(tag `packages`, before the tool package is packed), and the tool package and the extracted files with
`dotnet fileassert --results artifacts/fileassert-sbommark-{os}.trx sbommark`; both store the results as OTS
evidence. The documentation job downloads the packages of the Windows build and runs
`dotnet sbommark report <package> --depth 1 --dependencies all --group license --build-dependencies` on the
library package and on the tool package, joins the two reports into `docs/build_notes/generated/sbom.md` for the
Build Notes, and its FileAssert `build-notes` assertions check that the report lists the shipped and the build-time
components. VersionMark records the SbomMark version (`sbommark`) in the build notes. Each invocation is a single
process call with no persistent state.

The tool project sets `SbomMarkDecorationFile` to `sbom-decoration.yaml`, which credits Simon Cropp as the
supplier and manufacturer of the source-only Polyfill package, whose nuspec names only the package as its author,
and records the upstream source repository and a description of the package. The library project does not
reference Polyfill and sets no decoration file.
