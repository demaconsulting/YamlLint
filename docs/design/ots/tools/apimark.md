## ApiMark

This document describes the integration and usage design for the `ApiMark` OTS software item.

### Purpose

ApiMark (`DemaConsulting.ApiMark.MSBuild`) is chosen to generate the Markdown API reference of the
`DemaConsulting.YamlLint` library from its compiled assembly and XML documentation file. It produces a
hierarchical, gradually-disclosed reference (an index, namespace pages, type pages, and member pages) that is
shipped inside the NuGet package, so that consumers and AI coding agents can read what the public API is for
and how to use it without leaving the package. It is a build-time tool and never ships as a dependency.

### Features Used

- **Assembly-based API documentation generation**: reads the compiled library assembly and its companion XML
  documentation file and extracts the documentation of the public types and members, including the
  `NamespaceDoc` carrier of each namespace.
- **Hierarchical Markdown output**: emits the API index (`api.md`), namespace pages, type pages, and member
  pages in a folder structure that mirrors the namespace hierarchy.
- **Landing text**: `ApiMarkLibraryDescription` supplies the install line, target frameworks, a hello-world
  example, and the starting points that open `api.md`.
- **Documentation enforcement**: `ApiMarkEnforceDocs=Public` with `ApiMarkEnforceDocsSeverity=Error` fails the
  build when a public member lacks an XML documentation summary, so the shipped reference cannot develop gaps.
- **NuGet package inclusion**: `ApiMarkPackDocs=true` packs the generated files into the `api/` folder of the
  package.

### Integration Pattern

ApiMark is consumed as the `DemaConsulting.ApiMark.MSBuild` package reference (`PrivateAssets="All"`, so it is
not a dependency of the library's consumers) in `DemaConsulting.YamlLint.csproj`, not as a dotnet tool. It runs
during `dotnet build` once per build, for the first target framework, because the public surface is identical
across the target frameworks. It writes the Markdown to the `api/` folder of the project, which is excluded
from source control by the `src/**/api/` rule of `.gitignore` and from the document linters. During
`dotnet pack` the files are packed under `api/` in the package. The CI build job then runs FileAssert with the
`packages` tag on the packed library package (`ApiMark_NuGetPackageContainsDocs` in `.fileassert.yaml`), which
proves that ApiMark ran and produced the namespace pages. VersionMark records the ApiMark version
(`apimark-msbuild`) in the build notes.
